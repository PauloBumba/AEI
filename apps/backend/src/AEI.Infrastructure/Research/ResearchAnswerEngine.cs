using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AEI.Application.Common.Interfaces;
using AEI.Application.Research.Ports;
using AEI.Domain.Electoral;
using AEI.Domain.Knowledge;
using AEI.Domain.Predictions;
using AEI.Domain.Signals;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Research;

/// <summary>
/// Motor de resposta do Research Desk — port do pipeline do backend
/// legado (ResearchEndpoints.Answer/RagAnswer) sobre as entidades
/// canónicas. Ordem: intenção estruturada (SQL, sempre correto) → RAG
/// interno (keyword + embedding semântico) → síntese LLM com grounding
/// por frase → verificação → aprendizagem de respostas verified.
/// OPÇÃO A: pesquisa web NÃO entra no fluxo principal — é endpoint
/// separado sempre rotulado como não verificado.
/// </summary>
public sealed class ResearchAnswerEngine(AeiDbContext db, IAiGateway aiGateway) : IResearchAnswerEngine
{
    private sealed record WebHit(string Title, string Snippet, string Url);
    private sealed record InternalHit(string Kind, int Id, string Snippet);

    public async Task<ResearchEngineResult> AnswerAsync(
        string question,
        IReadOnlyList<(string Question, string Answer)> history,
        CancellationToken cancellationToken = default)
    {
        var historyList = history.Select(h => (h.Question, h.Answer)).ToList();
        var (answer, citations, model, _) = await AnswerCoreAsync(question, historyList, cancellationToken);

        var verification = VerifyAnswer(answer, citations, model, webDomains: 0);
        return new ResearchEngineResult(answer, model, citations, verification);
    }

    // ===== núcleo =====

    private async Task<(string Answer, List<ResearchCitationDraft> Citations, string Model, int WebDomains)> AnswerCoreAsync(
        string question, List<(string q, string a)>? history, CancellationToken ct)
    {
        var q = Norm(question);
        var cites = new List<ResearchCitationDraft>();

        // ── intenção estruturada ─────────────────────────────────────
        if (q.Contains("quantas provincias") || (q.Contains("provincias") && (q.Contains("quantas") || q.Contains("numero") || q.Contains("tem"))))
        {
            var n = await db.Provinces.CountAsync(ct);
            var ids = await db.Provinces.Select(p => p.Id).ToListAsync(ct);
            cites.Add(new("Province", ids.FirstOrDefault(), $"{n} províncias na divisão administrativa atual (Lei n.º 14/24)"));
            return ($"Angola tem **{n} províncias** na divisão administrativa atual (Lei n.º 14/24 de 2024). " +
                    "Historicamente eram 18 — as províncias Icolo e Bengo, Moxico-Leste, Cubango e Cuando foram criadas em 2022–2024.", cites, "aei-structured-v1", 0);
        }
        if (q.Contains("provincias") && (q.Contains("lista") || q.Contains("nomes") || q.Contains("quais")))
        {
            var ps = await db.Provinces.OrderBy(p => p.Name).ToListAsync(ct);
            foreach (var p in ps.Take(3)) cites.Add(new("Province", p.Id, $"{p.Name} ({p.Code})"));
            return ($"As {ps.Count} províncias de Angola: " + string.Join(", ", ps.Select(p => p.Name)) + ".", cites, "aei-structured-v1", 0);
        }
        var yearMatch = Regex.Match(q, @"(19|20)\d{2}");
        var year = yearMatch.Success ? int.Parse(yearMatch.Value) : 0;

        // ── província mencionada (capital, população, resultados) ────
        var provs = await db.Provinces.ToListAsync(ct);
        Province? prov = null;
        foreach (var p in provs.OrderByDescending(p => Norm(p.Name).Length))
        {
            var pn = Norm(p.Name);
            if (pn.Length >= 3 && Regex.IsMatch(q, $@"\b{Regex.Escape(pn)}\b")) { prov = p; break; }
        }
        if (prov != null)
        {
            cites.Add(new("Province", prov.Id, $"{prov.Name} ({prov.Code})"));
            var cap = prov.Capital ?? "não registada";
            var pop = prov.Population?.ToString("N0", CultureInfo.GetCultureInfo("pt-PT")) ?? "não disponível";

            if (q.Contains("capital"))
                return ($"A capital de **{prov.Name}** é **{cap}**. População estimada (INE): {pop} habitantes.", cites, "aei-structured-v1", 0);
            if (q.Contains("populacao") || q.Contains("habitantes") || q.Contains("pessoas") || q.Contains("quantos habitantes"))
                return ($"**{prov.Name}** tem aproximadamente **{pop} habitantes** (estimativa INE). Capital: {cap}.", cites, "aei-structured-v1", 0);
            if (q.Contains("resultado") || q.Contains("ganhou") || q.Contains("votos") || q.Contains("eleic") || q.Contains("venceram") || q.Contains("partido"))
            {
                var y = year > 0 ? year : 2022;
                var el = await db.Elections.FirstOrDefaultAsync(e => e.Year == y, ct);
                if (el != null)
                {
                    var tops = await db.ElectoralResults
                        .Where(r => r.ElectionId == el.Id && r.ProvinceId == prov.Id && r.CandidacyId != null)
                        .OrderByDescending(r => r.Percentage).Take(3)
                        .Select(r => new { r.Id, r.Percentage, r.Candidacy!.FullName,
                            Acronym = r.Candidacy!.Party != null ? r.Candidacy.Party.Acronym : null })
                        .ToListAsync(ct);
                    if (tops.Count > 0)
                    {
                        foreach (var t in tops) cites.Add(new("OfficialResult", t.Id, $"{t.FullName} — {t.Percentage}% em {prov.Name} ({y})"));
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
            var el = await db.Elections.FirstOrDefaultAsync(e => e.Year == year, ct);
            if (el != null)
            {
                var top = await db.ElectoralResults
                    .Where(r => r.ElectionId == el.Id && r.ProvinceId == null && r.CandidacyId != null)
                    .OrderByDescending(r => r.Percentage)
                    .Select(r => new { r.Id, r.Percentage, r.Candidacy!.FullName,
                        Acronym = r.Candidacy!.Party != null ? r.Candidacy.Party.Acronym : null,
                        PartyName = r.Candidacy!.Party != null ? r.Candidacy.Party.Name : null })
                    .FirstOrDefaultAsync(ct);
                if (top != null)
                {
                    cites.Add(new("OfficialResult", top.Id, $"{top.FullName} ({top.Acronym ?? top.PartyName}) — {top.Percentage}% em {year}"));
                    return ($"Em **{year}** venceu **{top.FullName}** ({top.Acronym ?? top.PartyName}) com **{top.Percentage}%** dos votos, segundo o resultado oficial.", cites, "aei-structured-v1", 0);
                }
            }
            return ("Não tenho resultado oficial registado para essa eleição. Os resultados disponíveis no AEI são de 2022 (nacional e por província).", cites, "aei-structured-v1", 0);
        }
        if (q.Contains("resultado") || q.Contains("votacao") || q.Contains("votos"))
        {
            var y = year > 0 ? year : 2022;
            var el = await db.Elections.FirstOrDefaultAsync(e => e.Year == y, ct);
            if (el != null)
            {
                var tops = await db.ElectoralResults
                    .Where(r => r.ElectionId == el.Id && r.ProvinceId == null && r.CandidacyId != null)
                    .OrderByDescending(r => r.Percentage).Take(3)
                    .Select(r => new { r.Id, r.Percentage, r.Candidacy!.FullName,
                        Acronym = r.Candidacy!.Party != null ? r.Candidacy.Party.Acronym : null,
                        PartyName = r.Candidacy!.Party != null ? r.Candidacy.Party.Name : null })
                    .ToListAsync(ct);
                foreach (var t in tops) cites.Add(new("OfficialResult", t.Id, $"{t.FullName} — {t.Percentage}%"));
                if (tops.Count > 0)
                {
                    var txt = string.Join("; ", tops.Select(t => $"{t.FullName} ({t.Acronym ?? t.PartyName ?? "ind."}) {t.Percentage}%"));
                    return ($"Resultados nacionais de **{y}** (CNE): {txt}.", cites, "aei-structured-v1", 0);
                }
            }
        }
        if (q.Contains("previsao") || q.Contains("previsoes") || (q.Contains("2027") && q.Contains("quem")))
        {
            var run = await db.PredictionRuns.OrderByDescending(r => r.RunAt).FirstOrDefaultAsync(ct);
            if (run != null)
            {
                var est = await db.PredictionEstimates.Where(e => e.RunId == run.Id)
                    .OrderByDescending(e => e.PointEstimate).Take(3)
                    .Select(e => new { e.Id, e.PointEstimate, e.Candidacy!.FullName })
                    .ToListAsync(ct);
                foreach (var e in est) cites.Add(new("PredictionEstimate", e.Id, $"estimativa {e.PointEstimate}%"));
                var txt = string.Join("; ", est.Select(e => $"{e.FullName} ~{e.PointEstimate}%"));
                return ($"A previsão AEI para 2027 (run #{run.Id}, modelo {run.ModelId}) estimula: {txt}. " +
                        "São estimativas com incerteza — não são resultados oficiais nem sondagens.", cites, "aei-prediction-v1", 0);
            }
            return ("Ainda não existe nenhuma previsão registada. O motor preditivo (predict.py) gera runs quando há sinais de atenção.", cites, "aei-prediction-v1", 0);
        }
        if (q.Contains("sondagem") || q.Contains("pesquisa") || q.Contains("intencao de voto"))
        {
            var s = await db.PollingSurveys.OrderByDescending(x => x.FieldworkEnd).FirstOrDefaultAsync(ct);
            if (s != null)
            {
                cites.Add(new("PollingSurvey", s.Id, $"{s.Pollster} · {s.SampleSize} entrevistas"));
                var res = await db.PollingResults.Where(r => r.SurveyId == s.Id)
                    .OrderByDescending(r => r.Percentage).Take(3)
                    .Select(r => new { r.Id, r.Percentage, r.Candidacy!.FullName }).ToListAsync(ct);
                var txt = string.Join("; ", res.Select(r => $"{r.FullName} {r.Percentage}%"));
                return ($"Sondagem mais recente ({s.Pollster}, campo até {s.FieldworkEnd:dd/MM/yyyy}, {s.SampleSize} entrevistas): {txt}.", cites, "aei-poll-v1", 0);
            }
            return ("Não há sondagens representativas registadas. A âncora de calibração usa apenas sondagens com metodologia documentada.", cites, "aei-poll-v1", 0);
        }
        if (q.Contains("atencao") || q.Contains("sinais") || q.Contains("redes sociais") || q.Contains("menções"))
        {
            var top = await db.AttentionMetrics.Where(m => m.EntityType == "candidate")
                .OrderByDescending(m => m.TotalEngagement).Take(3).ToListAsync(ct);
            foreach (var m in top) cites.Add(new("AttentionMetric", m.Id, $"{m.EntityReference} — eng {m.TotalEngagement}"));
            var txt = string.Join("; ", top.Select(m => $"{m.EntityReference} ({m.PublicationsCount} pubs, eng {m.TotalEngagement})"));
            return ($"Os sinais de atenção mais fortes (7 dias): {txt}. Atenção pública ≠ intenção de voto.", cites, "aei-signals-v1", 0);
        }

        // ── partido mencionado (sigla ou nome) ──────────────────────
        var parties = await db.PoliticalParties.ToListAsync(ct);
        var party = parties.FirstOrDefault(p =>
            p.Acronym.Length >= 3 && Regex.IsMatch(q, $@"\b{Regex.Escape(p.Acronym.ToLowerInvariant())}\b") ||
            p.Name.Length > 5 && q.Contains(Norm(p.Name)));
        if (party != null)
        {
            cites.Add(new("Party", party.Id, $"{party.Acronym} — {party.Name}"));
            var founded = party.FoundedAt.HasValue ? $" Fundado em {party.FoundedAt:yyyy}." : "";
            var nCand = await db.Candidacies.CountAsync(c => c.PartyId == party.Id, ct);
            return ($"**{party.Acronym}** — {party.Name}.{founded} O AEI regista {nCand} candidatura(s) associada(s) a este partido.", cites, "aei-structured-v1", 0);
        }

        // ── RAG geral: pesquisa interna → síntese LLM → evidência ──
        return await RagAnswerAsync(question, q, cites, history, ct);
    }

    // ===== RAG =====

    static readonly HashSet<string> StopWords = new()
    {
        "que","qual","como","para","com","uma","sao","dos","das","the","and","qual","quais",
        "sobre","entre","quando","onde","porque","este","esta","isso","aqui","ali","voce",
        "tem","ter","foi","ser","mais","muito","pode","podem","fazer","diz","diga","gostaria",
        "aconteceu","acontece","disseram","afirmou","afirmaram","questao","coisa","pessoas","gente",
        "agora","hoje","ontem","sera","falar","falou","soube","soubes","queria","gostava",
        "quem","quais","onde","quando","porque","assim","ainda","quero","queres","sabe","disse"
    };

    static string Norm(string s)
    {
        var d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return Regex.Replace(sb.ToString(), @"[^\w\s]", " ");
    }

    static List<string> Keywords(string q) =>
        q.Split(' ', StringSplitOptions.RemoveEmptyEntries)
         .Where(w => w.Length > 3 && !StopWords.Contains(w))
         .Select(w => w.StartsWith("angolan") ? "angola" : w)
         .Distinct().Take(6).ToList();

    // Pesquisa interna: publicações e documentos do AEI por palavras-chave.
    private async Task<List<InternalHit>> RetrieveInternalAsync(List<string> kws, CancellationToken ct)
    {
        var hits = new List<InternalHit>();
        if (kws.Count == 0) return hits;
        try
        {
            var minMatches = kws.Count >= 2 ? 2 : 1;
            var recent = await db.SocialPublications.AsNoTracking()
                .Where(p => p.TextContent != null)
                .OrderByDescending(p => p.PublishedAt).Take(400)
                .Select(p => new { p.Id, p.TextContent }).ToListAsync(ct);
            hits.AddRange(recent
                .Where(p => kws.Count(k => p.TextContent!.Contains(k, StringComparison.OrdinalIgnoreCase)) >= minMatches)
                .Take(4)
                .Select(p => new InternalHit("publicação", p.Id,
                    p.TextContent!.Length > 220 ? p.TextContent[..220] : p.TextContent!)));

            var docs = await db.Documents.AsNoTracking().Take(400)
                .Select(d => new { d.Id, d.Title, d.Description, d.DocumentType, d.CreatedAt }).ToListAsync(ct);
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

    private async Task<List<InternalHit>> SemanticSearchAsync(string question, CancellationToken ct)
    {
        var hits = new List<InternalHit>();
        try
        {
            var qEmb = (await aiGateway.EmbedAsync(question, ct)).Vector;
            if (qEmb == null) return hits;
            var embs = await db.TextEmbeddings.AsNoTracking()
                .Where(e => e.OwnerType == "document" || e.OwnerType == "qa").ToListAsync(ct);
            if (embs.Count == 0) return hits;

            var scored = embs
                .Select(e => (e.OwnerId, Score: Cosine(qEmb, JsonSerializer.Deserialize<float[]>(e.EmbeddingJson) ?? [])))
                .OrderByDescending(x => x.Score).Where(x => x.Score > 0.5).Take(5).ToList();
            if (scored.Count == 0) return hits;

            var ownerIds = scored.Select(s => s.OwnerId).ToList();
            var docs = await db.Documents.AsNoTracking()
                .Where(d => ownerIds.Contains(d.Id)).ToListAsync(ct);
            foreach (var d in docs)
            {
                if (IsStaleLearned(d.DocumentType, d.CreatedAt)) continue;
                var snip = d.Title + (d.Description != null ? " — " + d.Description : "");
                hits.Add(new InternalHit("documento", d.Id, snip.Length > 220 ? snip[..220] : snip));
            }
        }
        catch { }
        return hits;
    }

    private static double Cosine(float[] a, float[] b)
    {
        double dot = 0, na = 0, nb = 0;
        for (var i = 0; i < a.Length && i < b.Length; i++) { dot += a[i] * b[i]; na += a[i] * a[i]; nb += b[i] * b[i]; }
        return na == 0 || nb == 0 ? 0 : dot / (Math.Sqrt(na) * Math.Sqrt(nb));
    }

    // Freshness: docs aprendidos automaticamente (web-learned/qa-learned)
    // expiram em 90 dias; docs curatorados não.
    private static bool IsStaleLearned(string? documentType, DateTime createdAt) =>
        (documentType is "web-learned" or "qa-learned")
        && createdAt < DateTime.UtcNow.AddDays(-90);

    private async Task<(string? Text, string Provider)> SynthesizeAsync(
        string question, List<InternalHit> internalHits, List<WebHit> webHits,
        List<(string q, string a)>? history, CancellationToken ct)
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
        return await aiGateway.CompleteAsync(sb.ToString(), ct);
    }

    // Grounding por frase: mantém só frases cujas palavras de conteúdo
    // aparecem no contexto recuperado. Devolve null → evidência crua.
    private static string? GroundAnswer(string answer, List<InternalHit> internalHits, List<WebHit> webHits)
    {
        var corpus = string.Join(" ", internalHits.Select(h => h.Snippet)
            .Concat(webHits.Select(w => w.Title + " " + w.Snippet))).ToLowerInvariant();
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

    // Verificação pré-envio: official (SQL) → verified (citada + números
    // confirmados + corroboração ≥2 fontes) → partial → unverified.
    private static ResearchVerification VerifyAnswer(
        string answer, List<ResearchCitationDraft> citations, string source, int webDomains)
    {
        if (source.StartsWith("aei-structured") || source.StartsWith("aei-signals"))
            return new("official", "official-data", "dados estruturados da BD (SQL) — sem IA generativa");

        var cited = answer.Contains("[AEI#") || answer.Contains("[Fonte:") || citations.Count > 0;
        if (!cited)
            return new("unverified", "none", "resposta sem fonte citada — verificar antes de usar");

        var srcGroups = citations.Select(c =>
        {
            string key;
            if (c.TargetType == "WebSource")
            {
                var m = Regex.Match(c.Snippet ?? "", @"https?://[^\s)]+");
                key = m.Success ? SourceHost(m.Value) : "web:desconhecido";
            }
            else key = $"{c.TargetType}:{c.TargetId}";
            return (key, Snippet: c.Snippet ?? "");
        }).ToList();
        var distinctSources = srcGroups.Select(g => g.key).Distinct().Count();

        var corroboration = distinctSources >= 3 ? "multi-source"
            : distinctSources == 2 ? "two-source"
            : webDomains >= 2 ? "multi-source"
            : webDomains == 1 ? "single-source"
            : distinctSources >= 2 ? "internal-multi" : "thin";

        var answerClean = Regex.Replace(answer, @"\[(AEI#|Fonte:)[^\]]*\]", " ");
        var nums = Regex.Matches(answerClean, @"\d[\d\s.,]*")
            .Select(m => m.Value.Trim()).Where(n => n.Length >= 2).Distinct().Take(12).ToList();

        static bool NumIn(string text, string n)
        {
            var compact = n.Replace(" ", "").Replace(".", ",").Replace(",", ".");
            var alt = compact.Replace(".", "");
            return text.Contains(n, StringComparison.OrdinalIgnoreCase)
                || text.Contains(compact, StringComparison.OrdinalIgnoreCase)
                || text.Contains(alt, StringComparison.OrdinalIgnoreCase);
        }
        var perNum = nums.Select(n => srcGroups.Where(g => NumIn(g.Snippet, n)).Select(g => g.key).Distinct().Count()).ToList();
        var unconfirmed = nums.Where((_, i) => perNum[i] == 0).Take(5).ToList();
        var corroboratedNums = perNum.Count(c => c >= 2);

        if (unconfirmed.Count > 0)
            return new("partial", corroboration, "fonte citada, mas números não confirmados: " + string.Join(", ", unconfirmed));
        if (nums.Count > 0 && corroboratedNums == 0)
            return new("partial", corroboration, "números não corroborados por fontes independentes — possível fonte única disfarçada");
        if (corroboration is "single-source" or "thin")
            return new("partial", corroboration, "resposta apoiada numa única fonte — tratar com cautela");
        return new("verified", corroboration, "citações válidas e números confirmados nas fontes");
    }

    private static string SourceHost(string url)
    {
        try { return new Uri(url).Host; } catch { return "desconhecido"; }
    }

    // Aprende com as próprias respostas: síntese LLM bem-sucedida vira
    // Document "qa-learned" + embedding — perguntas iguais ou próximas
    // passam a ser respondidas internamente.
    private async Task LearnFromAnswerAsync(
        string question, string answer, string provider, string verStatus, CancellationToken ct)
    {
        try
        {
            var q = question.Trim();
            var title = "P: " + (q.Length > 140 ? q[..140] : q);
            var desc = $"R[{provider}|{verStatus}]: {answer}";

            var doc = await db.Documents.FirstOrDefaultAsync(d => d.Title == title, ct);
            if (doc == null)
            {
                doc = new Document(title, DateTime.UtcNow, "qa-learned", desc);
                db.Documents.Add(doc);
                await db.SaveChangesAsync(ct);

                var emb = await aiGateway.EmbedAsync($"{title}. {desc}", ct);
                if (emb.Vector != null)
                    db.TextEmbeddings.Add(new TextEmbedding("qa", doc.Id, emb.Model,
                        JsonSerializer.Serialize(emb.Vector), DateTime.UtcNow));
                await db.SaveChangesAsync(ct);
            }
            else if (doc.Description != desc)
            {
                doc.Refresh(desc, DateTime.UtcNow);
                await db.SaveChangesAsync(ct);
            }
        }
        catch { }
    }

    private async Task<(string Answer, List<ResearchCitationDraft> Citations, string Model, int WebDomains)> RagAnswerAsync(
        string question, string q, List<ResearchCitationDraft> cites,
        List<(string q, string a)>? history, CancellationToken ct)
    {
        var kws = Keywords(q);
        if (history is { Count: > 0 })
            foreach (var hk in Keywords(Norm(history[^1].q)).Take(4))
                if (!kws.Contains(hk)) kws.Add(hk);
        var internalHits = await RetrieveInternalAsync(kws, ct);

        // OPÇÃO A — a pesquisa web NÃO entra no fluxo principal.
        var webHits = new List<WebHit>();
        var webDomains = 0;

        var semQ = history is { Count: > 0 } ? $"{question} {history[^1].q}" : question;
        internalHits.AddRange(await SemanticSearchAsync(semQ, ct));
        internalHits = internalHits.GroupBy(h => (h.Kind, h.Id)).Select(g => g.First()).ToList();

        foreach (var h in internalHits.Take(4))
            cites.Add(new(h.Kind == "documento" ? "Document" : "SocialPublication", h.Id,
                h.Snippet.Length > 140 ? h.Snippet[..140] : h.Snippet));

        var synth = internalHits.Count > 0
            ? await SynthesizeAsync(question, internalHits, webHits, history, ct)
            : ((string? Text, string Provider))(null, "none");
        if (synth.Text != null)
        {
            var grounded = GroundAnswer(synth.Text, internalHits, webHits);
            if (grounded != null)
            {
                var ver = VerifyAnswer(grounded, cites, $"aei-rag-v1+llm:{synth.Provider}", webDomains);
                if (ver.Status == "verified")
                    await LearnFromAnswerAsync(question, grounded, synth.Provider, ver.Status, ct);

                var outText = ver.Status == "partial"
                    ? "**Atenção:** resposta de confiança parcial — fonte única ou números por confirmar nas fontes.\n\n" + grounded
                    : grounded;
                return (outText, cites, $"aei-rag-v1+llm:{synth.Provider}", webDomains);
            }
        }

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
