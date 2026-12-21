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

public record AskRequest(string Question, string? AnonymousId);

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
                return Results.Ok(await AskCore(db, httpFactory, cache, question, anon));
            }
            catch (Exception ex)
            {
                // Fallback total: BD indisponível → responde só com pesquisa web
                Console.WriteLine($"[research] ask falhou ({ex.GetType().Name}) — modo web-only");
                try
                {
                    var web = await WebSearch(httpFactory, question, question);
                    var synth = web.Count > 0 ? await Synthesize(httpFactory, cache, question, new(), web) : (null, "none");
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
    static async Task<object> AskCore(AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache, string question, string anon)
    {
        var session = new ResearchSession { AnonymousId = anon, StartedAt = DateTime.UtcNow };
        db.ResearchSessions.Add(session);
        var query = new ResearchQuery { Session = session, Question = question, AskedAt = DateTime.UtcNow };
        db.ResearchQueries.Add(query);
        await db.SaveChangesAsync();

        var (answer, citations, source) = await Answer(db, hf, cache, question);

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

        return new
        {
            sessionId = session.Id, answerId = ans.Id,
            answer = ans.Answer, modelVersion = ans.ModelVersion,
            citations = citations.Select(c => new { type = c.tt, id = c.tid, snippet = c.snip }),
        };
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
            try { await AskCore(db, hf, cache, q, "gap-retry"); }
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

    static async Task<(string answer, List<(string tt, int tid, string snip)> cites, string model)> Answer(
        AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache, string question)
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
                    "Historicamente eram 18 — as províncias Icolo e Bengo, Moxico-Leste, Cubango e Cuando foram criadas em 2022–2024.", cites, "aei-structured-v1");
        }
        if (q.Contains("provincias") && (q.Contains("lista") || q.Contains("nomes") || q.Contains("quais")))
        {
            var ps = await db.Provinces.OrderBy(p => p.Name).ToListAsync();
            foreach (var p in ps.Take(3)) cites.Add(("Province", p.Id, $"{p.Name} ({p.Code})"));
            return ($"As {ps.Count} províncias de Angola: " + string.Join(", ", ps.Select(p => p.Name)) + ".", cites, "aei-structured-v1");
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
                return ($"A capital de **{prov.Name}** é **{cap}**. População estimada (INE): {pop} habitantes.", cites, "aei-structured-v1");
            if (q.Contains("populacao") || q.Contains("habitantes") || q.Contains("pessoas") || q.Contains("quantos habitantes"))
                return ($"**{prov.Name}** tem aproximadamente **{pop} habitantes** (estimativa INE). Capital: {cap}.", cites, "aei-structured-v1");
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
                        return ($"Em **{prov.Name}** ({y}): {txt}.", cites, "aei-structured-v1");
                    }
                }
                return ($"Não há resultados provinciais de **{y}** registados para **{prov.Name}** — a eleição de 2022 decorreu na divisão de 18 províncias; províncias criadas depois podem não ter dados próprios.", cites, "aei-structured-v1");
            }
            return ($"**{prov.Name}** ({prov.Code}) — capital: **{cap}**; população estimada INE: **{pop}** habitantes. Posso detalhar resultados eleitorais, capital ou população.", cites, "aei-structured-v1");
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
                    return ($"Em **{year}** venceu **{top.FullName}** ({top.Acronym ?? top.PartyName}) com **{top.Percentage}%** dos votos, segundo o resultado oficial.", cites, "aei-structured-v1");
                }
            }
            return ("Não tenho resultado oficial registado para essa eleição. Os resultados disponíveis no AEI são de 2022 (nacional e por província).", cites, "aei-structured-v1");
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
                    return ($"Resultados nacionais de **{y}** (CNE): {txt}.", cites, "aei-structured-v1");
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
                        "São estimativas com incerteza — não são resultados oficiais nem sondagens.", cites, "aei-prediction-v1");
            }
            return ("Ainda não existe nenhuma previsão registada. O motor preditivo (predict.py) gera runs quando há sinais de atenção.", cites, "aei-prediction-v1");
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
                return ($"Sondagem mais recente ({s.Pollster}, campo até {s.FieldworkEnd:dd/MM/yyyy}, {s.SampleSize} entrevistas): {txt}.", cites, "aei-poll-v1");
            }
            return ("Não há sondagens representativas registadas. A âncora de calibração usa apenas sondagens com metodologia documentada.", cites, "aei-poll-v1");
        }
        if (q.Contains("atencao") || q.Contains("sinais") || q.Contains("redes sociais") || q.Contains("menções"))
        {
            var top = await db.AttentionMetrics.Where(m => m.EntityType == "candidate")
                .OrderByDescending(m => m.TotalEngagement).Take(3).ToListAsync();
            foreach (var m in top) cites.Add(("AttentionMetric", m.Id, $"{m.EntityReference} — eng {m.TotalEngagement}"));
            var txt = string.Join("; ", top.Select(m => $"{m.EntityReference} ({m.PublicationsCount} pubs, eng {m.TotalEngagement})"));
            return ($"Os sinais de atenção mais fortes (7 dias): {txt}. Atenção pública ≠ intenção de voto.", cites, "aei-signals-v1");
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
            return ($"**{party.Acronym}** — {party.Name}.{founded} O AEI regista {nCand} candidatura(s) associada(s) a este partido.", cites, "aei-structured-v1");
        }

        // ── RAG geral: pesquisa interna + web → síntese LLM → evidência ──
        var rag = await RagAnswer(db, hf, cache, question, q, cites);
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
            var recent = await db.SocialPublications
                .Where(p => p.TextContent != null)
                .OrderByDescending(p => p.PublishedAt).Take(400)
                .Select(p => new { p.Id, p.TextContent }).ToListAsync();
            var pubs = recent
                .Where(p => kws.Any(k => p.TextContent!.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .Take(4)
                .Select(p => new InternalHit("publicação", p.Id,
                    p.TextContent!.Length > 220 ? p.TextContent[..220] : p.TextContent!));
            hits.AddRange(pubs);

            var docs = await db.Documents.Take(200)
                .Select(d => new { d.Id, d.Title, d.Description }).ToListAsync();
            hits.AddRange(docs
                .Where(d => kws.Any(k => d.Title.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                                         (d.Description ?? "").Contains(k, StringComparison.OrdinalIgnoreCase)))
                .Take(3)
                .Select(d => new InternalHit("documento", d.Id,
                    d.Title + (d.Description != null ? " — " + (d.Description.Length > 160 ? d.Description[..160] : d.Description) : ""))));
        }
        catch { /* tabela pode não existir em ambientes antigos */ }
        return hits;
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
            var html = await http.GetStringAsync(
                $"https://lite.duckduckgo.com/lite/?q={Uri.EscapeDataString(question)}");

            // lite: <a rel="nofollow" href="//duckduckgo.com/l/?uddg=URL&..." class='result-link'>T</a>
            //       <td class='result-snippet'>S</td>
            var linkRe = new Regex(@"class='result-link'[^>]*href='([^']+)'[^>]*>(.*?)</a>", RegexOptions.Singleline);
            var snipRe = new Regex(@"class='result-snippet'[^>]*>(.*?)</td>", RegexOptions.Singleline);
            var links = linkRe.Matches(html).Cast<Match>().ToList();
            var snips = snipRe.Matches(html).Cast<Match>().ToList();
            for (var i = 0; i < Math.Min(links.Count, 6); i++)
            {
                var href = WebUtility.HtmlDecode(links[i].Groups[1].Value);
                var m = Regex.Match(href, @"uddg=([^&]+)");
                var url = m.Success ? Uri.UnescapeDataString(m.Groups[1].Value) : href;
                var title = WebUtility.HtmlDecode(Regex.Replace(links[i].Groups[2].Value, "<[^>]+>", "")).Trim();
                var snip = i < snips.Count
                    ? WebUtility.HtmlDecode(Regex.Replace(snips[i].Groups[1].Value, "<[^>]+>", "")).Trim()
                    : "";
                if (title.Length > 3) hits.Add(new WebHit(title, snip.Length > 300 ? snip[..300] : snip, url));
            }
        }
        catch (Exception ex) { Console.WriteLine($"[research] ddg falhou: {ex.Message}"); }

        // Wikipédia pt — pesquisa full-text (list=search) com excertos (sem chave, estável)
        try
        {
            var http = hf.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(10);
            // Wikimedia exige User-Agent descritivo — sem ele devolve 403
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AEI-ResearchDesk/0.1 (observatorio eleitoral; contacto: aei@localhost)");
            var w = await http.GetFromJsonAsync<JsonElement>(
                $"https://pt.wikipedia.org/w/api.php?action=query&list=search&srsearch={Uri.EscapeDataString(searchQuery)}&srlimit=4&format=json&utf8=1");
            if (w.TryGetProperty("query", out var qp) && qp.TryGetProperty("search", out var arr))
            {
                foreach (var item in arr.EnumerateArray().Take(4))
                {
                    var title = item.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                    var raw = item.TryGetProperty("snippet", out var s) ? s.GetString() ?? "" : "";
                    var snip = WebUtility.HtmlDecode(Regex.Replace(raw, "<[^>]+>", "")).Trim();
                    if (title.Length > 3)
                        hits.Add(new WebHit($"Wikipédia: {title}", snip.Length > 300 ? snip[..300] : snip,
                            $"https://pt.wikipedia.org/wiki/{Uri.EscapeDataString(title.Replace(' ', '_'))}"));
                }
            }
            else Console.WriteLine("[research] wiki: estrutura JSON inesperada");
        }
        catch (Exception ex) { Console.WriteLine($"[research] wiki falhou: {ex.Message}"); }
        return hits;
    }


    // Síntese LLM: Gemini (se key válida) → Ollama local (1.5b→4b) → Pollinations → null.
    // Devolve (texto, provider) — o provider fica registado para auditoria/aprendizagem.
    static async Task<(string? Text, string Provider)> Synthesize(IHttpClientFactory hf, IDistributedCache cache, string question,
        List<InternalHit> internalHits, List<WebHit> webHits)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Eres o assistente do AEI (Angola Election Intelligence), observatório de dados eleitorais angolanos.");
        sb.AppendLine("Responde em português de Angola, de forma factual e curta (máx. 150 palavras), usando APENAS o contexto abaixo.");
        sb.AppendLine("A pergunta pode vir com girias ou expressões angolanas (ex.: 'bazuka', 'kitson', 'mãe', 'brother') — interpreta o sentido real antes de responder.");
        sb.AppendLine("Regras: cita SEMPRE cada facto com [AEI#id] ou [Fonte: título] no fim da resposta; se o contexto não chegar, diz 'Não tenho informação verificável suficiente'; nunca inventes números nem fontes; distingue facto de interpretação.");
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
        var prompt = sb.ToString();

        // cache Redis: mesma pergunta+contexto → mesma síntese (LLM local é lento em CPU)
        var llmKey = "aei:llm:resp:" + Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(prompt)))[..24];
        var cachedResp = await cache.GetStringAsync(llmKey);
        if (cachedResp != null) return (cachedResp, "cache");

        // 1) Gemini — se a key existir no ambiente
        var geminiKey = Environment.GetEnvironmentVariable("AEI_GEMINI_API_KEY")
                     ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                     ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY");
        if (!string.IsNullOrWhiteSpace(geminiKey))
        {
            try
            {
                var http = hf.CreateClient();
                http.Timeout = TimeSpan.FromSeconds(30);
                var body = JsonSerializer.Serialize(new
                {
                    contents = new[] { new { parts = new[] { new { text = prompt } } } },
                    generationConfig = new { temperature = 0.2, maxOutputTokens = 400 }
                });
                var resp = await http.PostAsync(
                    $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={geminiKey}",
                    new StringContent(body, Encoding.UTF8, "application/json"));
                if (resp.IsSuccessStatusCode)
                {
                    var j = await resp.Content.ReadFromJsonAsync<JsonElement>();
                    var txt = j.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                    if (!string.IsNullOrWhiteSpace(txt))
                    {
                        var ans = txt.Trim();
                        await cache.SetStringAsync(llmKey, ans,
                            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24) });
                        return (ans, "gemini");
                    }
                }
            }
            catch { }
        }

        // 2) Ollama local — privado, sem custo, corre em CPU.
        // Ordem: 1.5b (mais rápido) → instruct 4b (melhor qualidade) → qwen3:4b.
        foreach (var model in new[] { "qwen2.5-coder:1.5b", "qwen3:4b-instruct-2507-q4_K_M", "qwen3:4b" })
        {
            try
            {
                var http = hf.CreateClient();
                http.Timeout = TimeSpan.FromSeconds(90);
                var resp = await http.PostAsync("http://localhost:11434/api/generate",
                    JsonContent.Create(new
                    {
                        model, prompt, stream = false, think = false,
                        options = new { temperature = 0.2, num_predict = 350 }
                    }));
                if (resp.IsSuccessStatusCode)
                {
                    var j = await resp.Content.ReadFromJsonAsync<JsonElement>();
                    var txt = j.TryGetProperty("response", out var r) ? r.GetString()?.Trim() : null;
                    if (!string.IsNullOrWhiteSpace(txt) && txt.Length > 30)
                    {
                        await cache.SetStringAsync(llmKey, txt,
                            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24) });
                        return (txt, $"ollama:{model}");
                    }
                }
            }
            catch { }
        }

        // 3) Pollinations — melhor esforço (rate limit apertado)
        try
        {
            var http = hf.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(40);
            var resp = await http.PostAsync("https://text.pollinations.ai/",
                JsonContent.Create(new { messages = new[] { new { role = "user", content = prompt } }, model = "openai-fast" }));
            if (resp.IsSuccessStatusCode)
            {
                var txt = (await resp.Content.ReadAsStringAsync()).Trim();
                if (txt.Length > 30)
                {
                    await cache.SetStringAsync(llmKey, txt,
                        new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24) });
                    return (txt, "pollinations");
                }
            }
        }
        catch { }
        return (null, "none");
    }

    // Embedding local via Ollama (nomic-embed-text, ~274MB, corre em CPU).
    // Cache Redis 7 dias: mesmo texto → mesmo vetor, sem chamar o Ollama.
    static async Task<float[]?> EmbedText(IHttpClientFactory hf, IDistributedCache cache, string text)
    {
        var embKey = "aei:embed:" + Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..24];
        var cachedEmb = await cache.GetStringAsync(embKey);
        if (cachedEmb != null)
            try { return JsonSerializer.Deserialize<float[]>(cachedEmb); } catch { }

        try
        {
            var http = hf.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(20);
            var resp = await http.PostAsync("http://localhost:11434/api/embed",
                JsonContent.Create(new { model = "nomic-embed-text", input = text.Length > 2000 ? text[..2000] : text }));
            if (!resp.IsSuccessStatusCode) return null;
            var j = await resp.Content.ReadFromJsonAsync<JsonElement>();
            if (!j.TryGetProperty("embeddings", out var arr) || arr.GetArrayLength() == 0) return null;
            var vec = arr[0].EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
            await cache.SetStringAsync(embKey, JsonSerializer.Serialize(vec),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7) });
            return vec;
        }
        catch { return null; }
    }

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
            var qEmb = await EmbedText(hf, cache, question);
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
                var snip = d.Title + (d.Description != null ? " — " + d.Description : "");
                hits.Add(new InternalHit("documento", d.Id, snip.Length > 220 ? snip[..220] : snip));
            }
        }
        catch { }
        return hits;
    }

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
                var doc = await db.Documents.FirstOrDefaultAsync(d => d.Title == title);
                if (doc == null)
                {
                    doc = new Document
                    {
                        Title = title,
                        DocumentType = "web-learned",
                        Description = $"{h.Snippet} — fonte: {h.Url}",
                        SourceId = src.Id,
                    };
                    db.Documents.Add(doc);
                    await db.SaveChangesAsync();

                    // embedding semântico do documento aprendido (melhor esforço)
                    var vec = await EmbedText(hf, cache, $"{title}. {h.Snippet}");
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
        string question, string answer, string provider)
    {
        try
        {
            var q = question.Trim();
            var title = "P: " + (q.Length > 140 ? q[..140] : q);
            var desc = $"R[{provider}]: {answer}";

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

                var vec = await EmbedText(hf, cache, $"{title}. {desc}");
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
                doc.Description = desc;
                await db.SaveChangesAsync();
            }
        }
        catch { }
    }

    static async Task<(string, List<(string tt, int tid, string snip)>, string)> RagAnswer(
        AeiDbContext db, IHttpClientFactory hf, IDistributedCache cache, string question, string q,
        List<(string tt, int tid, string snip)> cites)
    {
        var kws = Keywords(q);
        var internalHits = await RetrieveInternal(db, kws);
        var searchQuery = string.Join(" ", kws.Take(6));
        if (searchQuery.Length <= 3) searchQuery = question;

        // cache Redis: resultados web da mesma pesquisa servem 12h
        var cacheKey = "aei:research:web:" + Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(searchQuery)))[..24];
        List<WebHit>? webHits = null;
        var cached = await cache.GetStringAsync(cacheKey);
        if (cached != null)
            try { webHits = JsonSerializer.Deserialize<List<WebHit>>(cached); } catch { }
        if (webHits == null)
        {
            webHits = await WebSearch(hf, question, searchQuery);
            if (webHits.Count > 0)
                await cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(webHits),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12) });
        }
        await LearnFromWeb(db, hf, cache, webHits); // aprende: fontes boas viram Documents/Claims+embeddings

        // pesquisa semântica — encontra docs por significado, não só por palavra
        internalHits.AddRange(await SemanticSearch(db, hf, cache, question));
        internalHits = internalHits.GroupBy(h => (h.Kind, h.Id)).Select(g => g.First()).ToList();

        foreach (var h in internalHits.Take(4))
            cites.Add((h.Kind == "documento" ? "Document" : "SocialPublication", h.Id,
                h.Snippet.Length > 140 ? h.Snippet[..140] : h.Snippet));

        var synth = await Synthesize(hf, cache, question, internalHits, webHits);
        if (synth.Text != null)
        {
            // Aprendizagem contínua: só respostas ancoradas em fontes citadas
            // ([AEI#]/[Fonte:]) viram conhecimento — evita gravar alucinações
            // do modelo local como se fossem factos.
            if (synth.Text.Contains("[AEI#") || synth.Text.Contains("[Fonte:"))
                await LearnFromAnswer(db, hf, cache, question, synth.Text, synth.Provider);
            return (synth.Text, cites, $"aei-rag-v1+llm:{synth.Provider}");
        }

        // Sem LLM: devolve a evidência encontrada, rotulada — nunca inventa.
        if (webHits.Count > 0)
        {
            var sb = new StringBuilder("Encontrei estas fontes relevantes (resumo automático indisponível — LLM offline):\n\n");
            foreach (var w in webHits.Take(4))
                sb.AppendLine($"• **{w.Title}** — {w.Snippet}\n  {w.Url}\n");
            sb.Append("*(fontes web — informação geral, não verificada editorialmente pelo AEI)*");
            return (sb.ToString(), cites, "aei-rag-v1+web");
        }
        if (internalHits.Count > 0)
        {
            var sb = new StringBuilder("Encontrei conteúdo relacionado no AEI:\n\n");
            foreach (var h in internalHits.Take(4)) sb.AppendLine($"• [{h.Kind} #{h.Id}] {h.Snippet}\n");
            return (sb.ToString(), cites, "aei-rag-v1+internal");
        }

        return ("Não encontrei informação suficiente nas fontes do AEI nem na pesquisa web. " +
                "Posso responder com precisão sobre: eleições e resultados (CNE), províncias, " +
                "candidatos, partidos, previsões 2027, sondagens e sinais de atenção.", cites, "aei-structured-v1");
    }
}

// Job Hangfire: re-tenta lacunas de conhecimento diariamente.
// Quando a base de dados cresce (novos documentos, resultados, fontes),
// perguntas antes sem resposta passam a ser respondidas sozinhas.
public class ResearchGapRetryJob(IServiceProvider sp)
{
    public Task Run() => ResearchEndpoints.RetryGaps(sp);
}
