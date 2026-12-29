using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AEI.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace AEI.Api;

public record AskRequest(string Question, string? AnonymousId, int? SessionId);
public record AiCompleteRequest(string Prompt);

// AI Research Desk — RAG sobre dados estruturados do AEI.
// Ordem: intenção estruturada (SQL, sempre correto) → DuckDuckGo (fallback
// internet, rotulado como não verificado) → "sem informação" honesto.
// Toda resposta cita registos reais (ResearchCitation.TargetId = Id real).
public static class ResearchEndpoints
{
    public static void MapResearch(this WebApplication app)
    {
        app.MapPost("/api/research/ask", async (AskRequest req, AeiDbContext db, IHttpClientFactory httpFactory, IDistributedCache cache) =>
        {
            var question = (req.Question ?? "").Trim();
            if (question.Length < 3) return Results.BadRequest(new { error = "pergunta demasiado curta" });
            if (question.Length > 500) return Results.BadRequest(new { error = "máximo 500 caracteres" });

            var anon = string.IsNullOrWhiteSpace(req.AnonymousId) ? Guid.NewGuid().ToString("N")[..16] : req.AnonymousId;
            try
            {
                return Results.Ok(await AskCore(db, httpFactory, cache, question, anon, req.SessionId));
            }
            catch (Exception ex)
            {
                // Fallback total: BD indisponível → responde só com pesquisa web
                Console.WriteLine($"[research] ask falhou ({ex.GetType().Name}) — modo web-only");
                try
                {
                    var web = await WebSearch(httpFactory, question, question);
                    var synth = web.Count > 0 ? await Synthesize(db, httpFactory, cache, question, new(), web) : (null, "none");
                    var llm = synth.Text;
                    var answer = llm ?? (web.Count > 0
                        ? "Encontrei fontes web (base de dados temporariamente indisponível):\n\n" +
                          string.Join("\n", web.Take(4).Select(w => $"• **{w.Title}** — {w.Snippet}\n  {w.Url}"))
                        : "Serviço temporariamente indisponível. Tenta novamente dentro de momentos.");
                    return Results.Ok(new
                    {
                        sessionId = 0, answerId = 0, answer,
                        modelVersion = "aei-web-only-fallback", citations = Array.Empty<object>()
                    });
                }
                catch { return Results.Json(new { error = "serviço temporariamente indisponível" }, statusCode: 503); }
            }
        });

        // Pesquisa web AVULSA — fora do fluxo do observatório.
        // Resultados são fontes externas genéricas: NUNCA verificados pelo
        // AEI, nunca entram na base de conhecimento. Rotulado sempre.
        app.MapPost("/api/research/web", async (AskRequest req, IHttpClientFactory hf, IDistributedCache cache) =>
        {
            var question = (req.Question ?? "").Trim();
            if (question.Length < 3) return Results.BadRequest(new { error = "pergunta demasiado curta" });
            if (question.Length > 300) return Results.BadRequest(new { error = "máximo 300 caracteres" });
            var kws = Keywords(Norm(question));
            var searchQuery = string.Join(" ", kws.Take(6));
            if (searchQuery.Length <= 3) searchQuery = question;

            var cacheKey = "aei:research:web:v2:" + Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(searchQuery)))[..24];
            List<WebHit>? hits = null;
            var cached = await cache.GetStringAsync(cacheKey);
            if (cached != null)
                try { hits = JsonSerializer.Deserialize<List<WebHit>>(cached); } catch { }
            hits ??= await WebSearch(hf, question, searchQuery);
            if (hits.Count > 0)
                await cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(hits),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12) });

            return Results.Ok(new
            {
                verified = false,
                disclaimer = "fontes web externas — informação geral, NÃO verificada editorialmente pelo AEI",
                results = hits.Select(h => new { h.Title, h.Snippet, h.Url }),
            });
        });

        // Lacunas de conhecimento: perguntas cuja última resposta foi "sem informação".
        // O job ResearchGapRetry re-tenta-as — quando a BD crescer, são respondidas sozinhas.
        app.MapGet("/api/research/gaps", async (AeiDbContext db) =>
        {
            var recent = await db.ResearchAnswers
                .OrderByDescending(a => a.AnsweredAt).Take(300)
                .Select(a => new { a.Answer, a.AnsweredAt, Q = a.Query.Question })
                .ToListAsync();
            var latest = recent.GroupBy(x => x.Q).Select(g => g.First())
                .Where(x => x.Answer.StartsWith("Não encontrei") || x.Answer.Contains("LLM offline"))
                .OrderByDescending(x => x.AnsweredAt).Take(20)
                .Select(x => new { question = x.Q, lastAsked = x.AnsweredAt })
                .ToList();
            return Results.Ok(new { gaps = latest, count = latest.Count });
        });
    }

    // Núcleo: sessão → pergunta → resposta → citações persistidas.
    static async Task<object> AskCore(AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache, string question, string anon, int? sessionId)
    {
        // sessão existente (chat multi-turn) ou nova
        var session = sessionId is { } sid ? await db.ResearchSessions.FindAsync(sid) : null;
        if (session == null)
        {
            session = new ResearchSession { AnonymousId = anon, StartedAt = DateTime.UtcNow };
            db.ResearchSessions.Add(session);
        }
        var query = new ResearchQuery { Session = session, Question = question, AskedAt = DateTime.UtcNow };
        db.ResearchQueries.Add(query);
        await db.SaveChangesAsync();

        // memória curta da conversa: últimas 4 trocas pergunta→resposta.
        // Serve só para perceber referências ("isso", "e em Benguela?") —
        // os factos continuam a ter de vir das fontes actuais.
        var history = (await db.ResearchAnswers
            .Where(a => a.Query.SessionId == session.Id)
            .OrderByDescending(a => a.AnsweredAt).Take(4)
            .Select(a => new { a.Answer, Q = a.Query.Question }).ToListAsync())
            .Select(x => (x.Q, x.Answer)).ToList();

        var (answer, citations, source, webDomains) = await Answer(db, hf, cache, question, history);

        var ans = new ResearchAnswer
        {
            Query = query, Answer = answer,
            ModelVersion = source, AnsweredAt = DateTime.UtcNow,
        };
        db.ResearchAnswers.Add(ans);
        await db.SaveChangesAsync();
        foreach (var (tt, tid, snip) in citations)
            db.ResearchCitations.Add(new ResearchCitation { Answer = ans, TargetType = tt, TargetId = tid, Snippet = snip });
        await db.SaveChangesAsync();

        var verification = VerifyAnswer(answer, citations, source, webDomains);

        return new
        {
            sessionId = session.Id, answerId = ans.Id,
            answer = ans.Answer, modelVersion = ans.ModelVersion,
            citations = citations.Select(c => new { type = c.tt, id = c.tid, snippet = c.snip }),
            verification,
        };
    }

    // Verificação pré-envio: a resposta só sai com estatuto explícito.
    // - official: dados estruturados (SQL) — a BD é a fonte, sem IA generativa
    // - verified: resposta LLM citada, números confirmados, corroboração ≥2 fontes
    // - partial:  citada mas números não confirmados OU fonte web única
    // - unverified: sem citações — utilizador deve tratar com cautela
    // Anti fake-news: factos sustentados por um só domínio web são rebaixados.
    record VerificationResult(string Status, string Corroboration, string Detail);

    static VerificationResult VerifyAnswer(string answer, List<(string tt, int tid, string snip)> citations, string source, int webDomains)
    {
        if (source.StartsWith("aei-structured") || source.StartsWith("aei-signals"))
            return new("official", "official-data", "dados estruturados da BD (SQL) — sem IA generativa");

        var cited = answer.Contains("[AEI#") || answer.Contains("[Fonte:") || citations.Count > 0;
        if (!cited)
            return new("unverified", "none", "resposta sem fonte citada — verificar antes de usar");

        // corroboração por FONTE independente: WebSource agrupa por domínio
        // do URL; citações internas por (tipo,id). Duas páginas do mesmo
        // domínio = UMA fonte — acabar com o "multi-source" falso.
        var srcGroups = citations.Select(c =>
        {
            string key;
            if (c.tt == "WebSource")
            {
                var m = Regex.Match(c.snip, @"https?://[^\s)]+");
                key = m.Success ? SourceHost(m.Value) : "web:desconhecido";
            }
            else key = $"{c.tt}:{c.tid}";
            return (key, c.snip);
        }).ToList();
        var distinctSources = srcGroups.Select(g => g.key).Distinct().Count();

        var corroboration = distinctSources >= 3 ? "multi-source"
            : distinctSources == 2 ? "two-source"
            : webDomains >= 2 ? "multi-source"
            : webDomains == 1 ? "single-source"
            : distinctSources >= 2 ? "internal-multi" : "thin";

        // números relevantes da resposta (%, populações, anos) —
        // marcadores de citação [AEI#48]/[Fonte: X] são removidos primeiro:
        // os ids não são factos e contaminavam a verificação
        var answerClean = Regex.Replace(answer, @"\[(AEI#|Fonte:)[^\]]*\]", " ");
        var nums = Regex.Matches(answerClean, @"\d[\d\s.,]*")
            .Select(m => m.Value.Trim()).Where(n => n.Length >= 2).Distinct().Take(12).ToList();

        // para cada número: em quantas fontes independentes ele aparece?
        bool NumIn(string text, string n)
        {
            var compact = n.Replace(" ", "").Replace(".", ",").Replace(",", ".");
            var alt = compact.Replace(".", "");
            return text.Contains(n, StringComparison.OrdinalIgnoreCase)
                || text.Contains(compact, StringComparison.OrdinalIgnoreCase)
                || text.Contains(alt, StringComparison.OrdinalIgnoreCase);
        }
        var perNum = nums.Select(n => srcGroups.Where(g => NumIn(g.snip, n)).Select(g => g.key).Distinct().Count()).ToList();
        var unconfirmed = nums.Where((_, i) => perNum[i] == 0).Take(5).ToList();
        var corroboratedNums = perNum.Count(c => c >= 2);

        if (unconfirmed.Count > 0)
            return new("partial", corroboration, "fonte citada, mas números não confirmados: " + string.Join(", ", unconfirmed));
        // fact-level: se a resposta tem números, pelo menos um tem de estar
        // em 2+ fontes independentes — senão a corroboração é só aparente
        if (nums.Count > 0 && corroboratedNums == 0)
            return new("partial", corroboration, "números não corroborados por fontes independentes — possível fonte única disfarçada");
        if (corroboration is "single-source" or "thin")
            return new("partial", corroboration, "resposta apoiada numa única fonte — tratar com cautela");
        return new("verified", corroboration, "citações válidas e números confirmados nas fontes");
    }

    static string SourceHost(string url)
    {
        try { return new Uri(url).Host; } catch { return "desconhecido"; }
    }

    // Grounding por frase: mantém só frases cujas palavras de conteúdo
    // aparecem no contexto recuperado (fontes internas + web).
    // Devolve null se nada sobreviver → o chamador usa a evidência crua.
    static string? GroundAnswer(string answer, List<InternalHit> internalHits, List<WebHit> webHits)
    {
        var corpus = string.Join(" ", internalHits.Select(h => h.Snippet)
            .Concat(webHits.Select(w => w.Title + " " + w.Snippet))).ToLowerInvariant();
        // stems de 5 chars: "independência"/"independente" → "indep" —
        // overlap por radical, não por palavra exacta (paráfrases passam)
        static string Stem(string w) => w.Length > 5 ? w[..5] : w;
        var corpusStems = corpus.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim(".,;:()!?\"'".ToCharArray())).Where(w => w.Length >= 4)
            .Select(Stem).ToHashSet();
        var kept = new List<string>();
        foreach (var raw in answer.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var sent in Regex.Split(raw, @"(?<=[.!?])\s+"))
            {
                var s = sent.Trim();
                if (s.Length < 3) continue;
                // marcadores de citação e cabeçalhos passam sempre
                if (s.Contains("[AEI#") || s.Contains("[Fonte:") || s.StartsWith("**") || s.StartsWith("- "))
                { kept.Add(s); continue; }
                var words = Regex.Matches(s.ToLowerInvariant(), @"[\wÀ-ú]{4,}")
                    .Select(m => m.Value).Where(w => !StopWords.Contains(w)).Distinct().ToList();
                if (words.Count == 0) { kept.Add(s); continue; }
                var overlap = words.Count(w => corpusStems.Contains(Stem(w)));
                if (overlap >= Math.Max(1, (int)Math.Ceiling(words.Count * 0.3)))
                    kept.Add(s);
            }
        }
        var grounded = string.Join(" ", kept).Trim();
        return grounded.Length >= 40 ? grounded : null;
    }

    // Re-tenta lacunas de conhecimento (chamado pelo job Hangfire).
    public static async Task RetryGaps(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var hf = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
        var cache = scope.ServiceProvider.GetRequiredService<IDistributedCache>();

        var recent = await db.ResearchAnswers
            .OrderByDescending(a => a.AnsweredAt).Take(500)
            .Select(a => new { a.Answer, a.AnsweredAt, Q = a.Query.Question })
            .ToListAsync();
        var gaps = recent.GroupBy(x => x.Q)
            .Select(g => g.First())
            .Where(x => x.Answer.StartsWith("Não encontrei") || x.Answer.Contains("LLM offline"))
            .OrderByDescending(x => x.AnsweredAt).Take(10)
            .Select(x => x.Q).ToList();

        foreach (var q in gaps)
        {
            try { await AskCore(db, hf, cache, q, "gap-retry", null); }
            catch (Exception ex) { Console.WriteLine($"[research] retry '{q[..Math.Min(40, q.Length)]}': {ex.Message}"); }
        }
    }

    static string Norm(string s)
    {
        var d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return Regex.Replace(sb.ToString(), @"[^\w\s]", " ");
    }

    static async Task<(string answer, List<(string tt, int tid, string snip)> cites, string model, int webDomains)> Answer(
        AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache, string question,
        List<(string q, string a)>? history = null)
    {
        var q = Norm(question);
        var cites = new List<(string, int, string)>();

        // ── intenção estruturada ─────────────────────────────────────
        if (q.Contains("quantas provincias") || (q.Contains("provincias") && (q.Contains("quantas") || q.Contains("numero") || q.Contains("tem"))))
        {
            var n = await db.Provinces.CountAsync();
            var ids = await db.Provinces.Select(p => p.Id).ToListAsync();
            cites.Add(("Province", ids.FirstOrDefault(), $"{n} províncias na divisão administrativa atual (Lei n.º 14/24)"));
            return ($"Angola tem **{n} províncias** na divisão administrativa atual (Lei n.º 14/24 de 2024). " +
                    "Historicamente eram 18 — as províncias Icolo e Bengo, Moxico-Leste, Cubango e Cuando foram criadas em 2022–2024.", cites, "aei-structured-v1", 0);
        }
        if (q.Contains("provincias") && (q.Contains("lista") || q.Contains("nomes") || q.Contains("quais")))
        {
            var ps = await db.Provinces.OrderBy(p => p.Name).ToListAsync();
            foreach (var p in ps.Take(3)) cites.Add(("Province", p.Id, $"{p.Name} ({p.Code})"));
            return ($"As {ps.Count} províncias de Angola: " + string.Join(", ", ps.Select(p => p.Name)) + ".", cites, "aei-structured-v1", 0);
        }
        var yearMatch = Regex.Match(q, @"(19|20)\d{2}");
        var year = yearMatch.Success ? int.Parse(yearMatch.Value) : 0;

        // ── província mencionada (capital, população, resultados) ────
        var provs = await db.Provinces.ToListAsync();
        Province? prov = null;
        foreach (var p in provs.OrderByDescending(p => Norm(p.Name).Length))
        {
            var pn = Norm(p.Name);
            if (pn.Length >= 3 && Regex.IsMatch(q, $@"\b{Regex.Escape(pn)}\b")) { prov = p; break; }
        }
        if (prov != null)
        {
            cites.Add(("Province", prov.Id, $"{prov.Name} ({prov.Code})"));
            var cap = prov.Capital ?? "não registada";
            var pop = prov.Population?.ToString("N0", CultureInfo.GetCultureInfo("pt-PT")) ?? "não disponível";

            if (q.Contains("capital"))
                return ($"A capital de **{prov.Name}** é **{cap}**. População estimada (INE): {pop} habitantes.", cites, "aei-structured-v1", 0);
            if (q.Contains("populacao") || q.Contains("habitantes") || q.Contains("pessoas") || q.Contains("quantos habitantes"))
                return ($"**{prov.Name}** tem aproximadamente **{pop} habitantes** (estimativa INE). Capital: {cap}.", cites, "aei-structured-v1", 0);
            if (q.Contains("resultado") || q.Contains("ganhou") || q.Contains("votos") || q.Contains("eleic") || q.Contains("venceram") || q.Contains("partido"))
            {
                var y = year > 0 ? year : 2022;
                var el = await db.Elections.FirstOrDefaultAsync(e => e.Year == y);
                if (el != null)
                {
                    var tops = await db.OfficialResults
                        .Where(r => r.ElectionId == el.Id && r.ProvinceId == prov.Id && r.CandidateId != null)
                        .OrderByDescending(r => r.Percentage).Take(3)
                        .Select(r => new { r.Id, r.Percentage, r.Candidate!.FullName,
                            Acronym = r.Candidate!.Party != null ? r.Candidate.Party.Acronym : null })
                        .ToListAsync();
                    if (tops.Count > 0)
                    {
                        foreach (var t in tops) cites.Add(("OfficialResult", t.Id, $"{t.FullName} — {t.Percentage}% em {prov.Name} ({y})"));
                        var txt = string.Join("; ", tops.Select(t => $"{t.FullName} ({t.Acronym ?? "ind."}) {t.Percentage}%"));
                        return ($"Em **{prov.Name}** ({y}): {txt}.", cites, "aei-structured-v1", 0);
                    }
                }
                return ($"Não há resultados provinciais de **{y}** registados para **{prov.Name}** — a eleição de 2022 decorreu na divisão de 18 províncias; províncias criadas depois podem não ter dados próprios.", cites, "aei-structured-v1", 0);
            }
            return ($"**{prov.Name}** ({prov.Code}) — capital: **{cap}**; população estimada INE: **{pop}** habitantes. Posso detalhar resultados eleitorais, capital ou população.", cites, "aei-structured-v1", 0);
        }

        if ((q.Contains("quem ganhou") || q.Contains("vencedor") || q.Contains("venceu") || q.Contains("presidente")) && year > 0)
        {
            var el = await db.Elections.FirstOrDefaultAsync(e => e.Year == year);
            if (el != null)
            {
                var top = await db.OfficialResults
                    .Where(r => r.ElectionId == el.Id && r.ProvinceId == null && r.CandidateId != null)
                    .OrderByDescending(r => r.Percentage)
                    .Select(r => new { r.Id, r.Percentage, r.Candidate!.FullName, Acronym = r.Candidate!.Party != null ? r.Candidate.Party.Acronym : null, PartyName = r.Candidate!.Party != null ? r.Candidate.Party.Name : null })
                    .FirstOrDefaultAsync();
                if (top != null)
                {
                    cites.Add(("OfficialResult", top.Id, $"{top.FullName} ({top.Acronym ?? top.PartyName}) — {top.Percentage}% em {year}"));
                    return ($"Em **{year}** venceu **{top.FullName}** ({top.Acronym ?? top.PartyName}) com **{top.Percentage}%** dos votos, segundo o resultado oficial.", cites, "aei-structured-v1", 0);
                }
            }
            return ("Não tenho resultado oficial registado para essa eleição. Os resultados disponíveis no AEI são de 2022 (nacional e por província).", cites, "aei-structured-v1", 0);
        }
        if (q.Contains("resultado") || q.Contains("votacao") || q.Contains("votos"))
        {
            var y = year > 0 ? year : 2022;
            var el = await db.Elections.FirstOrDefaultAsync(e => e.Year == y);
            if (el != null)
            {
                var tops = await db.OfficialResults
                    .Where(r => r.ElectionId == el.Id && r.ProvinceId == null && r.CandidateId != null)
                    .OrderByDescending(r => r.Percentage).Take(3)
                    .Select(r => new { r.Id, r.Percentage, r.Candidate!.FullName, Acronym = r.Candidate!.Party != null ? r.Candidate.Party.Acronym : null, PartyName = r.Candidate!.Party != null ? r.Candidate.Party.Name : null })
                    .ToListAsync();
                foreach (var t in tops) cites.Add(("OfficialResult", t.Id, $"{t.FullName} — {t.Percentage}%"));
                if (tops.Count > 0)
                {
                    var txt = string.Join("; ", tops.Select(t => $"{t.FullName} ({t.Acronym ?? t.PartyName ?? "ind."}) {t.Percentage}%"));
                    return ($"Resultados nacionais de **{y}** (CNE): {txt}.", cites, "aei-structured-v1", 0);
                }
            }
        }
        if (q.Contains("previsao") || q.Contains("previsoes") || q.Contains("2027") && q.Contains("quem"))
        {
            var run = await db.PredictionRuns.OrderByDescending(r => r.RunAt).FirstOrDefaultAsync();
            if (run != null)
            {
                var est = await db.PredictionEstimates.Where(e => e.RunId == run.Id)
                    .OrderByDescending(e => e.PointEstimate).Take(3)
                    .Select(e => new { e.Id, e.PointEstimate, e.Candidate!.FullName })
                    .ToListAsync();
                foreach (var e in est) cites.Add(("PredictionEstimate", e.Id, $"estimativa {e.PointEstimate}%"));
                var txt = string.Join("; ", est.Select(e => $"{e.FullName} ~{e.PointEstimate}%"));
                return ($"A previsão AEI para 2027 (run #{run.Id}, modelo {run.ModelId}) estimula: {txt}. " +
                        "São estimativas com incerteza — não são resultados oficiais nem sondagens.", cites, "aei-prediction-v1", 0);
            }
            return ("Ainda não existe nenhuma previsão registada. O motor preditivo (predict.py) gera runs quando há sinais de atenção.", cites, "aei-prediction-v1", 0);
        }
        if (q.Contains("sondagem") || q.Contains("pesquisa") || q.Contains("intencao de voto"))
        {
            var s = await db.PollingSurveys.OrderByDescending(x => x.FieldworkEnd).FirstOrDefaultAsync();
            if (s != null)
            {
                cites.Add(("PollingSurvey", s.Id, $"{s.Pollster} · {s.SampleSize} entrevistas"));
                var res = await db.PollingResults.Where(r => r.SurveyId == s.Id)
                    .OrderByDescending(r => r.Percentage).Take(3)
                    .Select(r => new { r.Id, r.Percentage, r.Candidate!.FullName }).ToListAsync();
                var txt = string.Join("; ", res.Select(r => $"{r.FullName} {r.Percentage}%"));
                return ($"Sondagem mais recente ({s.Pollster}, campo até {s.FieldworkEnd:dd/MM/yyyy}, {s.SampleSize} entrevistas): {txt}.", cites, "aei-poll-v1", 0);
            }
            return ("Não há sondagens representativas registadas. A âncora de calibração usa apenas sondagens com metodologia documentada.", cites, "aei-poll-v1", 0);
        }
        if (q.Contains("atencao") || q.Contains("sinais") || q.Contains("redes sociais") || q.Contains("menções"))
        {
            var top = await db.AttentionMetrics.Where(m => m.EntityType == "candidate")
                .OrderByDescending(m => m.TotalEngagement).Take(3).ToListAsync();
            foreach (var m in top) cites.Add(("AttentionMetric", m.Id, $"{m.EntityReference} — eng {m.TotalEngagement}"));
            var txt = string.Join("; ", top.Select(m => $"{m.EntityReference} ({m.PublicationsCount} pubs, eng {m.TotalEngagement})"));
            return ($"Os sinais de atenção mais fortes (7 dias): {txt}. Atenção pública ≠ intenção de voto.", cites, "aei-signals-v1", 0);
        }

        // ── partido mencionado (sigla ou nome) ──────────────────────
        var parties = await db.Parties.ToListAsync();
        var party = parties.FirstOrDefault(p =>
            p.Acronym.Length >= 3 && Regex.IsMatch(q, $@"\b{Regex.Escape(p.Acronym.ToLowerInvariant())}\b") ||
            p.Name.Length > 5 && q.Contains(Norm(p.Name)));
        if (party != null)
        {
            cites.Add(("Party", party.Id, $"{party.Acronym} — {party.Name}"));
            var founded = party.FoundedAt.HasValue ? $" Fundado em {party.FoundedAt:yyyy}." : "";
            var nCand = await db.Candidates.CountAsync(c => c.PartyId == party.Id);
            return ($"**{party.Acronym}** — {party.Name}.{founded} O AEI regista {nCand} candidatura(s) associada(s) a este partido.", cites, "aei-structured-v1", 0);
        }

        // ── RAG geral: pesquisa interna + web → síntese LLM → evidência ──
        var rag = await RagAnswer(db, hf, cache, question, q, cites, history);
        return rag;
    }

    record WebHit(string Title, string Snippet, string Url);
    record InternalHit(string Kind, int Id, string Snippet);

    static readonly HashSet<string> StopWords = new()
    {
        "que","qual","como","para","com","uma","sao","dos","das","the","and","qual","quais",
        "sobre","entre","quando","onde","porque","este","esta","isso","aqui","ali","voce",
        "tem","ter","foi","ser","mais","muito","pode","podem","fazer","diz","diga","gostaria",
        "aconteceu","acontece","disseram","afirmou","afirmaram","questao","coisa","pessoas","gente",
        "agora","hoje","ontem","sera","falar","falou","soube","soubes","queria","gostava",
        "quem","quais","onde","quando","porque","assim","ainda","quero","queres","sabe","disse"
    };

    static List<string> Keywords(string q) =>
        q.Split(' ', StringSplitOptions.RemoveEmptyEntries)
         .Where(w => w.Length > 3 && !StopWords.Contains(w))
         .Select(w => w.StartsWith("angolan") ? "angola" : w)   // angolanas/angolano → angola
         .Distinct().Take(6).ToList();

    // Pesquisa interna: publicações e documentos do AEI por palavras-chave.
    static async Task<List<InternalHit>> RetrieveInternal(AeiDbContext db, List<string> kws)
    {
        var hits = new List<InternalHit>();
        if (kws.Count == 0) return hits;
        try
        {
            // conjunto limitado recente → filtro em memória (escala de dev; migrar p/ FTS quando crescer)
            // limiar de relevância: ≥2 keywords coincidentes quando a pergunta tem várias —
            // evita alimentar o LLM com contexto irrelevante (causa de alucinações)
            var minMatches = kws.Count >= 2 ? 2 : 1;
            var recent = await db.SocialPublications
                .Where(p => p.TextContent != null)
                .OrderByDescending(p => p.PublishedAt).Take(400)
                .Select(p => new { p.Id, p.TextContent }).ToListAsync();
            var pubs = recent
                .Where(p => kws.Count(k => p.TextContent!.Contains(k, StringComparison.OrdinalIgnoreCase)) >= minMatches)
                .Take(4)
                .Select(p => new InternalHit("publicação", p.Id,
                    p.TextContent!.Length > 220 ? p.TextContent[..220] : p.TextContent!));
            hits.AddRange(pubs);

            var docs = await db.Documents.Take(400)
                .Select(d => new { d.Id, d.Title, d.Description, d.DocumentType, d.CreatedAt }).ToListAsync();
            hits.AddRange(docs
                .Where(d => !IsStaleLearned(d.DocumentType, d.CreatedAt))
                .Where(d => kws.Count(k => d.Title.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                                           (d.Description ?? "").Contains(k, StringComparison.OrdinalIgnoreCase)) >= minMatches)
                .Take(3)
                .Select(d => new InternalHit("documento", d.Id,
                    d.Title + (d.Description != null ? " — " + (d.Description.Length > 160 ? d.Description[..160] : d.Description) : ""))));
        }
        catch { /* tabela pode não existir em ambientes antigos */ }
        return hits;
    }

    static async Task<string> FetchDdg(HttpClient http, string q)
    {
        try
        {
            return await http.GetStringAsync(
                $"https://lite.duckduckgo.com/lite/?q={Uri.EscapeDataString(q)}");
        }
        catch { return ""; }
    }

    static async Task<string> FetchBing(HttpClient http, string q)
    {
        try
        {
            return await http.GetStringAsync(
                $"https://www.bing.com/search?q={Uri.EscapeDataString(q)}&setlang=pt-PT&count=10");
        }
        catch { return ""; }
    }

    // Bing HTML: <li class="b_algo"> <h2><a href="bing.com/ck/a?...&u=a1BASE64">T</a></h2> <p>S</p>
    // O URL real vem em u=a1<base64>; snippets no <p> dentro do bloco.
    static List<WebHit> ParseBing(string html)
    {
        var hits = new List<WebHit>();
        var blocks = Regex.Split(html, @"<li class=""b_algo""").Skip(1);
        foreach (var b in blocks.Take(6))
        {
            var hm = Regex.Match(b, @"<h2[^>]*>\s*<a[^>]*href=""([^""]+)""[^>]*>(.*?)</a>", RegexOptions.Singleline);
            if (!hm.Success) continue;
            var url = DecodeBingUrl(WebUtility.HtmlDecode(hm.Groups[1].Value));
            // descarta URLs internas do Bing (/ck/a, /search) — só destinos http reais
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                || url.Contains("bing.com") || url.Contains("microsoft.com")) continue;
            var title = WebUtility.HtmlDecode(Regex.Replace(hm.Groups[2].Value, "<[^>]+>", "")).Trim();
            var sm = Regex.Match(b, @"<p[^>]*>(.*?)</p>", RegexOptions.Singleline);
            var snip = sm.Success
                ? WebUtility.HtmlDecode(Regex.Replace(sm.Groups[1].Value, "<[^>]+>", "")).Trim()
                : "";
            if (title.Length > 3)
                hits.Add(new WebHit(title, snip.Length > 400 ? snip[..400] : snip, url));
        }
        return hits;
    }

    static string DecodeBingUrl(string href)
    {
        var m = Regex.Match(href, @"[?&]u=a1([^&]+)");
        if (!m.Success) return href.StartsWith("http") ? href : "";
        try
        {
            var b64 = m.Groups[1].Value.Replace("-", "+").Replace("_", "/");
            b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
            return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(b64));
        }
        catch { return ""; }
    }

    // Pesquisa web: DuckDuckGo lite (pergunta completa) + Wikipédia full-text (keywords).
    static async Task<List<WebHit>> WebSearch(IHttpClientFactory hf, string question, string searchQuery)
    {
        var hits = new List<WebHit>();
        try
        {
            var http = hf.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(10);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AEI-ResearchDesk/0.1 (+observatorio eleitoral)");
            var httpB = hf.CreateClient();
            httpB.Timeout = TimeSpan.FromSeconds(10);
            httpB.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/125.0 Safari/537.36");
            var seen = new HashSet<string>();
            var queries = new[]
            {
                question,
                searchQuery + " angola",
                searchQuery + " (site:journals.ao OR site:rna.ao OR site:cne.ao OR site:gov.ao)"
            };
            // Bing é o motor principal (DDG bloqueia bots); DDG entra como complemento
            foreach (var q in queries)
            {
                var bhtml = await FetchBing(httpB, q);
                foreach (var h in ParseBing(bhtml))
                    if (seen.Add(h.Url)) hits.Add(h);
                if (hits.Count >= 14) break;
            }
            if (hits.Count < 14)
                foreach (var q in queries)
                {
                    var html = await FetchDdg(http, q);
                    if (html.Length == 0) continue;

                    // lite: <a rel="nofollow" href="//duckduckgo.com/l/?uddg=URL&..." class='result-link'>T</a>
                    //       <td class='result-snippet'>S</td>
                    var linkRe = new Regex(@"class='result-link'[^>]*href='([^']+)'[^>]*>(.*?)</a>", RegexOptions.Singleline);
                    var snipRe = new Regex(@"class='result-snippet'[^>]*>(.*?)</td>", RegexOptions.Singleline);
                    var links = linkRe.Matches(html).Cast<Match>().ToList();
                    var snips = snipRe.Matches(html).Cast<Match>().ToList();
                    for (var i = 0; i < links.Count && hits.Count < 14; i++)
                    {
                        var href = WebUtility.HtmlDecode(links[i].Groups[1].Value);
                        var m = Regex.Match(href, @"uddg=([^&]+)");
                        var url = m.Success ? Uri.UnescapeDataString(m.Groups[1].Value) : href;
                        if (!url.StartsWith("http") || !seen.Add(url)) continue;
                        var title = WebUtility.HtmlDecode(Regex.Replace(links[i].Groups[2].Value, "<[^>]+>", "")).Trim();
                        var snip = i < snips.Count
                            ? WebUtility.HtmlDecode(Regex.Replace(snips[i].Groups[1].Value, "<[^>]+>", "")).Trim()
                            : "";
                        if (title.Length > 3) hits.Add(new WebHit(title, snip.Length > 400 ? snip[..400] : snip, url));
                    }
                }
        }
        catch (Exception ex) { Console.WriteLine($"[research] ddg falhou: {ex.Message}"); }

        // Wikipédia pt + en — dois domínios independentes = corroboração
        // multi-source possível (pt.wikipedia.org ≠ en.wikipedia.org)
        try
        {
            var http = hf.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(10);
            // Wikimedia exige User-Agent descritivo — sem ele devolve 403
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AEI-ResearchDesk/0.1 (observatorio eleitoral; contacto: aei@localhost)");
            hits.AddRange(await WikiSearch(http, "pt", searchQuery, 5));
            hits.AddRange(await WikiSearch(http, "en", searchQuery, 3));
        }
        catch (Exception ex) { Console.WriteLine($"[research] wiki falhou: {ex.Message}"); }

        // GDELT — notícias mundiais em tempo real (API gratuita, sem chave).
        // Rate limit: 1 pedido/5s — com cache Redis de 12h é irrelevante.
        try
        {
            var http = hf.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(15);
            var g = await http.GetFromJsonAsync<JsonElement>(
                $"https://api.gdeltproject.org/api/v2/doc/doc?query={Uri.EscapeDataString(searchQuery + " angola")}&mode=artlist&maxrecords=8&format=json&sort=hybridrel");
            if (g.TryGetProperty("articles", out var arts))
                foreach (var a in arts.EnumerateArray().Take(6))
                {
                    var title = a.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                    var url = a.TryGetProperty("url", out var u) ? u.GetString() ?? "" : "";
                    var domain = a.TryGetProperty("domain", out var dm) ? dm.GetString() ?? "" : "";
                    var seen2 = a.TryGetProperty("seendate", out var sd) ? sd.GetString()?[..10] : "";
                    if (title.Length > 10 && url.StartsWith("http"))
                        hits.Add(new WebHit($"{domain}: {title}",
                            $"notícia registada pelo GDELT em {seen2} — sumário indisponível; abrir link para detalhe",
                            url));
                }
        }
        catch { /* GDELT rate-limit/falha → segue sem ele */ }

        // filtro de relevância web: resultado tem de partilhar keywords com a
        // pesquisa — mata lixo de buscadores (fóruns, microsoft.com, whatsapp)
        var wkws = Keywords(searchQuery);
        if (wkws.Count > 0)
        {
            var minW = wkws.Count >= 3 ? 2 : 1;
            hits = hits.Where(h =>
            {
                var text = (h.Title + " " + h.Snippet).ToLowerInvariant();
                return wkws.Count(k => text.Contains(k)) >= minW;
            }).ToList();
        }
        return hits;
    }

    // Wikipédia (qualquer língua): pesquisa + extract completo do artigo.
    static async Task<List<WebHit>> WikiSearch(HttpClient http, string lang, string query, int limit)
    {
        var hits = new List<WebHit>();
        var w = await http.GetFromJsonAsync<JsonElement>(
            $"https://{lang}.wikipedia.org/w/api.php?action=query&list=search&srsearch={Uri.EscapeDataString(query)}&srlimit={limit}&format=json&utf8=1");
        var wikiItems = new List<(string Title, string Snippet)>();
        if (w.TryGetProperty("query", out var qp) && qp.TryGetProperty("search", out var arr))
        {
            foreach (var item in arr.EnumerateArray().Take(limit))
            {
                var title = item.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                var raw = item.TryGetProperty("snippet", out var s) ? s.GetString() ?? "" : "";
                var snip = WebUtility.HtmlDecode(Regex.Replace(raw, "<[^>]+>", "")).Trim();
                if (title.Length > 3) wikiItems.Add((title, snip));
            }
        }

        // extract completo dos 3 melhores — contexto real para o grounding
        var extracts = new Dictionary<string, string>();
        var topTitles = wikiItems.Take(3).Select(x => x.Title).ToList();
        if (topTitles.Count > 0)
        {
            try
            {
                var ex = await http.GetFromJsonAsync<JsonElement>(
                    $"https://{lang}.wikipedia.org/w/api.php?action=query&prop=extracts&explaintext&redirects=1&titles={Uri.EscapeDataString(string.Join("|", topTitles))}&format=json&utf8=1");
                if (ex.TryGetProperty("query", out var qx) && qx.TryGetProperty("pages", out var pages))
                    foreach (var p in pages.EnumerateObject())
                        if (p.Value.TryGetProperty("extract", out var xt) && xt.GetString() is { Length: > 60 } ext)
                            extracts[p.Value.TryGetProperty("title", out var pt) ? pt.GetString() ?? "" : ""] = ext;
            }
            catch { /* extract é best-effort */ }
        }

        foreach (var (title, snip) in wikiItems)
        {
            var body = extracts.TryGetValue(title, out var ext) ? ext : snip;
            if (body.Length > 1400) body = body[..1400];
            hits.Add(new WebHit($"Wikipedia({lang}): {title}", body,
                $"https://{lang}.wikipedia.org/wiki/{Uri.EscapeDataString(title.Replace(' ', '_'))}"));
        }
        return hits;
    }


    // Síntese LLM via AiGateway: a cadeia é dirigida pela tabela AiProviders
    // (ordem, enable, budget) com fallback para a cadeia por defeito.
    // Devolve (texto, provider) — o provider fica registado para auditoria/aprendizagem.
    static async Task<(string? Text, string Provider)> Synthesize(AeiDbContext? db, IHttpClientFactory hf,
        IDistributedCache cache, string question,
        List<InternalHit> internalHits, List<WebHit> webHits,
        List<(string q, string a)>? history = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Eres o assistente do AEI (Angola Election Intelligence), observatório de dados eleitorais angolanos.");
        sb.AppendLine("Responde em português de Angola, de forma factual e completa (entre 60 e 150 palavras), usando APENAS o contexto abaixo.");
        sb.AppendLine("A pergunta pode vir com girias ou expressões angolanas (ex.: 'bazuka', 'kitson', 'mãe', 'brother') — interpreta o sentido real antes de responder.");
        sb.AppendLine("Regras: PROIBIDO responder de memória ou conhecimento geral — só podes afirmar o que está no contexto; cita cada facto com [AEI#id] ou [Fonte: título] no fim; se o contexto não cobrir a pergunta, diz 'Não tenho informação verificável suficiente' e lista as fontes encontradas; nunca inventes números, nomes nem fontes; distingue facto de interpretação.");
        if (internalHits.Count > 0)
        {
            sb.AppendLine("\nContexto AEI:");
            foreach (var h in internalHits) sb.AppendLine($"- [AEI#{h.Id} {h.Kind}] {h.Snippet}");
        }
        if (webHits.Count > 0)
        {
            sb.AppendLine("\nFontes web:");
            foreach (var w in webHits.Take(5)) sb.AppendLine($"- [Fonte: {w.Title}] {w.Snippet}");
        }
        sb.AppendLine($"\nPergunta: {question}");

        // memória curta da conversa — só para resolver referências.
        // Regra explícita: factos continuam a ter de vir do contexto/fontes,
        // nunca da conversa (evita propagação de alucinações entre turnos).
        if (history is { Count: > 0 })
        {
            sb.AppendLine("\nConversa anterior nesta sessão (contexto de referência, NÃO são fontes):");
            foreach (var (hq, ha) in history.Take(4))
            {
                var hq2 = hq.Length > 120 ? hq[..120] : hq;
                var ha2 = ha.Length > 300 ? ha[..300] : ha;
                sb.AppendLine($"P: {hq2}\nR: {ha2}");
            }
            sb.AppendLine("Regra: usa a conversa APENAS para perceber referências ('isso', 'ele', 'e em X?'). Todos os factos têm de vir do contexto/fontes abaixo — se a conversa disser algo que as fontes não confirmam, ignora.");
        }
        var prompt = sb.ToString();

        // a cadeia de providers é dirigida pela tabela AiProviders via AiGateway
        // (com fallback para a cadeia por defeito se a BD falhar)
        return await AiGateway.CompleteAsync(db, hf, cache, prompt);
    }

    // Embedding via AiGateway: providers Kind="embedding" da BD
    // (fallback Ollama nomic-embed-text). Cache Redis 7 dias no gateway.
    static Task<float[]?> EmbedText(AeiDbContext? db, IHttpClientFactory hf, IDistributedCache cache, string text)
        => AiGateway.EmbedAsync(db, hf, cache, text);

    static double Cosine(float[] a, float[] b)
    {
        double dot = 0, na = 0, nb = 0;
        for (var i = 0; i < a.Length && i < b.Length; i++) { dot += a[i] * b[i]; na += a[i] * a[i]; nb += b[i] * b[i]; }
        return na == 0 || nb == 0 ? 0 : dot / (Math.Sqrt(na) * Math.Sqrt(nb));
    }

    // Pesquisa semântica: embedding da pergunta × embeddings guardados (coseno em memória).
    static async Task<List<InternalHit>> SemanticSearch(AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache, string question)
    {
        var hits = new List<InternalHit>();
        try
        {
            var qEmb = await EmbedText(db, hf, cache, question);
            if (qEmb == null) return hits;
            var embs = await db.TextEmbeddings
                .Where(e => e.OwnerType == "document" || e.OwnerType == "qa").ToListAsync();
            if (embs.Count == 0) return hits;

            var scored = embs
                .Select(e => (e.OwnerId, Score: Cosine(qEmb, JsonSerializer.Deserialize<float[]>(e.EmbeddingJson) ?? Array.Empty<float>())))
                .OrderByDescending(x => x.Score).Where(x => x.Score > 0.5).Take(5).ToList();
            if (scored.Count == 0) return hits;

            var docs = await db.Documents.Where(d => scored.Select(s => s.OwnerId).Contains(d.Id)).ToListAsync();
            foreach (var d in docs)
            {
                if (IsStaleLearned(d.DocumentType, d.CreatedAt)) continue; // conhecimento velho não fundamenta resposta
                var snip = d.Title + (d.Description != null ? " — " + d.Description : "");
                hits.Add(new InternalHit("documento", d.Id, snip.Length > 220 ? snip[..220] : snip));
            }
        }
        catch { }
        return hits;
    }

    // Freshness: docs aprendidos automaticamente (web-learned/qa-learned) têm
    // validade de 90 dias — depois disso deixam de fundamentar respostas até
    // serem re-encontrados e re-validados. Docs curatorados (leis, resultados)
    // não expiram.
    static bool IsStaleLearned(string? documentType, DateTime createdAt) =>
        (documentType is "web-learned" or "qa-learned")
        && createdAt < DateTime.UtcNow.AddDays(-90);

    // Aprende com a internet: cada fonte web de qualidade vira Document +
    // SourceClaim + embedding semântico na BD — a próxima pergunta igual é
    // respondida internamente (keyword E semântica).
    static async Task LearnFromWeb(AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache, List<WebHit> hits)
    {
        var good = hits.Where(h => h.Snippet.Length > 80 && h.Url.StartsWith("http")).Take(3).ToList();
        foreach (var h in good)
        {
            try
            {
                var host = new Uri(h.Url).Host;
                var kind = host.EndsWith(".ao") ? "official"
                         : host.Contains("wikipedia") ? "encyclopedia" : "web";
                var src = await db.DataSources.FirstOrDefaultAsync(s => s.Name == host);
                if (src == null)
                {
                    src = new DataSource
                    {
                        Name = host,
                        Kind = kind,
                        Url = $"https://{host}",
                        ReliabilityNote = "aprendizagem automática do Research Desk — verificar antes de usar como oficial",
                        Active = true,
                    };
                    db.DataSources.Add(src);
                    await db.SaveChangesAsync();
                }

                var title = h.Title.Length > 200 ? h.Title[..200] : h.Title;
                var newDesc = $"{h.Snippet} — fonte: {h.Url}";
                var doc = await db.Documents.FirstOrDefaultAsync(d => d.Title == title);
                if (doc != null && (IsStaleLearned(doc.DocumentType, doc.CreatedAt) || doc.Description != newDesc))
                {
                    // re-validação: a fonte foi encontrada outra vez → o
                    // conhecimento é renovado (freshness self-healing)
                    doc.Description = newDesc;
                    doc.CreatedAt = DateTime.UtcNow;
                    await db.SaveChangesAsync();
                }
                if (doc == null)
                {
                    doc = new Document
                    {
                        Title = title,
                        DocumentType = "web-learned",
                        Description = newDesc,
                        SourceId = src.Id,
                    };
                    db.Documents.Add(doc);
                    await db.SaveChangesAsync();

                    // embedding semântico do documento aprendido (melhor esforço)
                    var vec = await EmbedText(db, hf, cache, $"{title}. {h.Snippet}");
                    if (vec != null)
                        db.TextEmbeddings.Add(new TextEmbedding
                        {
                            OwnerType = "document", OwnerId = doc.Id,
                            Model = "nomic-embed-text",
                            EmbeddingJson = JsonSerializer.Serialize(vec),
                        });
                }

                var claim = $"{h.Title}: {h.Snippet}";
                var exists = await db.SourceClaims.AnyAsync(c => c.SourceId == src.Id && c.Claim == claim);
                if (!exists)
                    db.SourceClaims.Add(new SourceClaim { Source = src, Claim = claim, SourceReference = h.Url });
            }
            catch { }
        }
        await db.SaveChangesAsync();
    }

    // Aprende com as próprias respostas: cada síntese LLM bem-sucedida
    // (Ollama local, Gemini, Pollinations — qualquer provider) é gravada
    // como Document "qa-learned" + embedding. Perguntas iguais ou
    // semanticamente próximas passam a ser respondidas internamente.
    static async Task LearnFromAnswer(AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache,
        string question, string answer, string provider, string verStatus)
    {
        try
        {
            var q = question.Trim();
            var title = "P: " + (q.Length > 140 ? q[..140] : q);
            var desc = $"R[{provider}|{verStatus}]: {answer}";

            var doc = await db.Documents.FirstOrDefaultAsync(d => d.Title == title);
            if (doc == null)
            {
                doc = new Document
                {
                    Title = title,
                    DocumentType = "qa-learned",
                    Description = desc,
                };
                db.Documents.Add(doc);
                await db.SaveChangesAsync();

                var vec = await EmbedText(db, hf, cache, $"{title}. {desc}");
                if (vec != null)
                    db.TextEmbeddings.Add(new TextEmbedding
                    {
                        OwnerType = "qa", OwnerId = doc.Id,
                        Model = "nomic-embed-text",
                        EmbeddingJson = JsonSerializer.Serialize(vec),
                    });
                await db.SaveChangesAsync();
            }
            else if (doc.Description != desc)
            {
                // Resposta melhorou/mudou de provider → atualiza o registo
                // e renova a validade (resposta verificada = conhecimento fresco)
                doc.Description = desc;
                doc.CreatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }
        }
        catch { }
    }

    static async Task<(string, List<(string tt, int tid, string snip)>, string, int)> RagAnswer(
        AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache, string question, string q,
        List<(string tt, int tid, string snip)> cites, List<(string q, string a)>? history = null)
    {
        var kws = Keywords(q);
        // pergunta de follow-up ("e o partido dele?") não tem referente nas
        // keywords — herda as do turno anterior para o retrieval encontrar
        // o assunto certo (Savimbi→UNITA) em vez de lixo genérico
        if (history is { Count: > 0 })
            foreach (var hk in Keywords(Norm(history[^1].q)).Take(4))
                if (!kws.Contains(hk)) kws.Add(hk);
        var internalHits = await RetrieveInternal(db, kws);

        // OPÇÃO A — observatório, não chatbot: a pesquisa web NÃO entra no
        // fluxo principal. Respostas vêm só de dados/documentos do AEI
        // (curadoria, não aprendizagem automática). Web é um endpoint
        // separado, sempre rotulado como não verificado.
        var webHits = new List<WebHit>();
        var webDomains = 0;

        // pesquisa semântica — em follow-ups embute também a pergunta anterior
        // ("e o partido dele?" sozinho não tem significado vectorial)
        var semQ = history is { Count: > 0 } ? $"{question} {history[^1].q}" : question;
        internalHits.AddRange(await SemanticSearch(db, hf, cache, semQ));
        internalHits = internalHits.GroupBy(h => (h.Kind, h.Id)).Select(g => g.First()).ToList();

        foreach (var h in internalHits.Take(4))
            cites.Add((h.Kind == "documento" ? "Document" : "SocialPublication", h.Id,
                h.Snippet.Length > 140 ? h.Snippet[..140] : h.Snippet));

        // Sem contexto interno → não chamar o LLM: sintetizar sem fontes do
        // AEI é inventar. Vai directo para "não encontrei" + sugestão do que cobre.
        var synth = internalHits.Count > 0
            ? await Synthesize(db, hf, cache, question, internalHits, webHits, history)
            : (null, "none");
        if (synth.Text != null)
        {
            // Grounding a nível de frase: o LLM só pode afirmar o que está no
            // contexto recuperado. Frases sem sobreposição com as fontes são
            // cortadas; se não sobrar nada → evidência, nunca texto inventado.
            var grounded = GroundAnswer(synth.Text, internalHits, webHits);
            if (grounded != null)
            {
                // Aprendizagem contínua: só respostas "verified" viram conhecimento.
                // "partial" é onde moram as alucinações — serve o utilizador mas
                // nunca entra na base.
                var ver = VerifyAnswer(grounded, cites, $"aei-rag-v1+llm:{synth.Provider}", webDomains);
                if (ver.Status == "verified")
                    await LearnFromAnswer(db, hf, cache, question, grounded, synth.Provider, ver.Status);

                // confiança parcial → aviso visível na própria resposta
                var outText = ver.Status == "partial"
                    ? "**Atenção:** resposta de confiança parcial — fonte única ou números por confirmar nas fontes.\n\n" + grounded
                    : grounded;
                return (outText, cites, $"aei-rag-v1+llm:{synth.Provider}", webDomains);
            }
            // grounded == null → resposta 100% inventada → cai para a evidência
        }

        // Sem LLM: devolve a evidência interna encontrada, rotulada.
        if (internalHits.Count > 0)
        {
            var sb = new StringBuilder("Encontrei conteúdo relacionado no AEI:\n\n");
            foreach (var h in internalHits.Take(4)) sb.AppendLine($"• [{h.Kind} #{h.Id}] {h.Snippet}\n");
            return (sb.ToString(), cites, "aei-rag-v1+internal", webDomains);
        }

        return ("Não encontrei informação sobre isso nos dados e documentos do AEI. " +
                "O observatório cobre: eleições e resultados oficiais (CNE), províncias, " +
                "candidatos, partidos, previsões 2027, sondagens e sinais de atenção. " +
                "Para temas fora deste âmbito, usa a pesquisa web (marcada como não verificada).", cites, "aei-structured-v1", webDomains);
    }
}

// Job Hangfire: re-tenta lacunas de conhecimento diariamente.
// Quando a base de dados cresce (novos documentos, resultados, fontes),
// perguntas antes sem resposta passam a ser respondidas sozinhas.
public class ResearchGapRetryJob(IServiceProvider sp)
{
    public Task Run() => ResearchEndpoints.RetryGaps(sp);
}
