using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AEI.Api.Domain;
using Microsoft.EntityFrameworkCore;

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
        app.MapPost("/api/research/ask", async (AskRequest req, AeiDbContext db, IHttpClientFactory httpFactory) =>
        {
            var question = (req.Question ?? "").Trim();
            if (question.Length < 3) return Results.BadRequest(new { error = "pergunta demasiado curta" });
            if (question.Length > 500) return Results.BadRequest(new { error = "máximo 500 caracteres" });

            var anon = string.IsNullOrWhiteSpace(req.AnonymousId) ? Guid.NewGuid().ToString("N")[..16] : req.AnonymousId;
            var session = new ResearchSession { AnonymousId = anon, StartedAt = DateTime.UtcNow };
            db.ResearchSessions.Add(session);
            var query = new ResearchQuery { Session = session, Question = question, AskedAt = DateTime.UtcNow };
            db.ResearchQueries.Add(query);
            await db.SaveChangesAsync();

            var (answer, citations, source) = await Answer(db, httpFactory, question);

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

            return Results.Ok(new
            {
                sessionId = session.Id, answerId = ans.Id,
                answer = ans.Answer, modelVersion = ans.ModelVersion,
                citations = citations.Select(c => new { type = c.tt, id = c.tid, snippet = c.snip }),
            });
        });
    }

    static string Norm(string s)
    {
        var d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return Regex.Replace(sb.ToString(), @"[^\w\s]", " ");
    }

    static async Task<(string answer, List<(string tt, int tid, string snip)> cites, string model)> Answer(
        AeiDbContext db, IHttpClientFactory hf, string question)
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

        // ── fallback: pesquisa web (DuckDuckGo/Wikipédia, sem chave) ──
        var web = await WebAnswer(hf, question);
        if (web != null)
            return ($"{web} *(fonte: pesquisa web — informação geral, não verificada editorialmente pelo AEI)*", cites, "aei-web-fallback-v1");

        return ("Não encontrei informação suficiente nas fontes do AEI nem na pesquisa web. " +
                "Posso responder sobre: eleições e resultados (CNE), províncias, candidatos, " +
                "previsões 2027, sondagens e sinais de atenção.", cites, "aei-structured-v1");
    }

    // Fallback internet: DuckDuckGo instant answer → Wikipédia (pt).
    // Rotulado como "não verificado pelo AEI" — nunca se passa por fonte oficial.
    static async Task<string?> WebAnswer(IHttpClientFactory hf, string q)
    {
        try
        {
            var http = hf.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(8);

            var ddg = $"https://api.duckduckgo.com/?q={Uri.EscapeDataString(q)}&format=json&no_html=1&skip_disambig=1";
            var j = await http.GetFromJsonAsync<JsonElement>(ddg);
            var abstractText = j.TryGetProperty("AbstractText", out var a) ? a.GetString() : null;
            if (!string.IsNullOrWhiteSpace(abstractText)) return abstractText.Trim();
            if (j.TryGetProperty("Answer", out var ans) && ans.ValueKind == JsonValueKind.String && ans.GetString()!.Length > 20)
                return ans.GetString()!.Trim();

            // Wikipédia: opensearch → summary do artigo
            var wiki = $"https://pt.wikipedia.org/w/api.php?action=opensearch&search={Uri.EscapeDataString(q)}&limit=1&namespace=0&format=json";
            var w = await http.GetFromJsonAsync<JsonElement>(wiki);
            if (w.ValueKind == JsonValueKind.Array && w.GetArrayLength() >= 2)
            {
                var title = w[1].EnumerateArray().FirstOrDefault().GetString();
                if (!string.IsNullOrWhiteSpace(title))
                {
                    var sum = await http.GetFromJsonAsync<JsonElement>(
                        $"https://pt.wikipedia.org/api/rest_v1/page/summary/{Uri.EscapeDataString(title)}");
                    if (sum.TryGetProperty("extract", out var ex) && ex.GetString() is { Length: > 40 } txt)
                        return $"{txt} (Wikipédia: {title})";
                }
            }
            return null;
        }
        catch { return null; }
    }
}
