using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using AEI.Application.Common.Interfaces;
using AEI.Application.Research.Ports;

namespace AEI.Infrastructure.Research;

/// <summary>
/// Pesquisa web avulsa — port do /api/research/web do legado.
/// Motores: Bing HTML (principal) → DuckDuckGo lite → Wikipédia pt/en →
/// GDELT. Cache ICacheService 12h por query. Resultados são SEMPRE
/// rotulados como não verificados — nunca entram na base de conhecimento.
/// </summary>
public sealed class WebResearchService(IHttpClientFactory httpFactory, ICacheService cache)
    : IWebResearchService
{
    private sealed record WebHit(string Title, string Snippet, string Url);

    public async Task<IReadOnlyList<WebSourceDto>> SearchAsync(
        string question, CancellationToken cancellationToken = default)
    {
        var kws = Keywords(Norm(question));
        var searchQuery = string.Join(" ", kws.Take(6));
        if (searchQuery.Length <= 3) searchQuery = question;

        var cacheKey = "aei:research:web:v2:" + Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(searchQuery)))[..24];

        List<WebHit>? hits = await cache.GetAsync<List<WebHit>>(cacheKey, cancellationToken);
        hits ??= await WebSearchAsync(question, searchQuery, cancellationToken);
        if (hits.Count > 0)
            await cache.SetAsync(cacheKey, hits, TimeSpan.FromHours(12), cancellationToken);

        return hits.Select(h => new WebSourceDto(h.Title, h.Snippet, h.Url)).ToList();
    }

    private static string Norm(string s)
    {
        var d = s.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (var c in d)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
        return Regex.Replace(sb.ToString(), @"[^\w\s]", " ");
    }

    private static readonly HashSet<string> StopWords = new()
    {
        "que","qual","como","para","com","uma","sao","dos","das","the","and","qual","quais",
        "sobre","entre","quando","onde","porque","este","esta","isso","aqui","ali","voce",
        "tem","ter","foi","ser","mais","muito","pode","podem","fazer","diz","diga","gostaria",
        "aconteceu","acontece","disseram","afirmou","afirmaram","questao","coisa","pessoas","gente",
        "agora","hoje","ontem","sera","falar","falou","soube","soubes","queria","gostava",
        "quem","quais","onde","quando","porque","assim","ainda","quero","queres","sabe","disse"
    };

    private static List<string> Keywords(string q) =>
        q.Split(' ', StringSplitOptions.RemoveEmptyEntries)
         .Where(w => w.Length > 3 && !StopWords.Contains(w))
         .Select(w => w.StartsWith("angolan") ? "angola" : w)
         .Distinct().Take(6).ToList();

    private async Task<string> FetchDdgAsync(HttpClient http, string q, CancellationToken ct)
    {
        try
        {
            return await http.GetStringAsync(
                $"https://lite.duckduckgo.com/lite/?q={Uri.EscapeDataString(q)}", ct);
        }
        catch { return ""; }
    }

    private async Task<string> FetchBingAsync(HttpClient http, string q, CancellationToken ct)
    {
        try
        {
            return await http.GetStringAsync(
                $"https://www.bing.com/search?q={Uri.EscapeDataString(q)}&setlang=pt-PT&count=10", ct);
        }
        catch { return ""; }
    }

    private static List<WebHit> ParseBing(string html)
    {
        var hits = new List<WebHit>();
        var blocks = Regex.Split(html, @"<li class=""b_algo""").Skip(1);
        foreach (var b in blocks.Take(6))
        {
            var hm = Regex.Match(b, @"<h2[^>]*>\s*<a[^>]*href=""([^""]+)""[^>]*>(.*?)</a>", RegexOptions.Singleline);
            if (!hm.Success) continue;
            var url = DecodeBingUrl(WebUtility.HtmlDecode(hm.Groups[1].Value));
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

    private static string DecodeBingUrl(string href)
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

    private async Task<List<WebHit>> WebSearchAsync(
        string question, string searchQuery, CancellationToken ct)
    {
        var hits = new List<WebHit>();
        try
        {
            var http = httpFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(10);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AEI-ResearchDesk/0.1 (+observatorio eleitoral)");
            var httpB = httpFactory.CreateClient();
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
            foreach (var q in queries)
            {
                var bhtml = await FetchBingAsync(httpB, q, ct);
                foreach (var h in ParseBing(bhtml))
                    if (seen.Add(h.Url)) hits.Add(h);
                if (hits.Count >= 14) break;
            }
            if (hits.Count < 14)
                foreach (var q in queries)
                {
                    var html = await FetchDdgAsync(http, q, ct);
                    if (html.Length == 0) continue;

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
        catch { }

        try
        {
            var http = httpFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(10);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AEI-ResearchDesk/0.1 (observatorio eleitoral; contacto: aei@localhost)");
            hits.AddRange(await WikiSearchAsync(http, "pt", searchQuery, 5, ct));
            hits.AddRange(await WikiSearchAsync(http, "en", searchQuery, 3, ct));
        }
        catch { }

        try
        {
            var http = httpFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(15);
            var g = await http.GetFromJsonAsync<JsonElement>(
                $"https://api.gdeltproject.org/api/v2/doc/doc?query={Uri.EscapeDataString(searchQuery + " angola")}&mode=artlist&maxrecords=8&format=json&sort=hybridrel", ct);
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
        catch { }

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

    private static async Task<List<WebHit>> WikiSearchAsync(
        HttpClient http, string lang, string query, int limit, CancellationToken ct)
    {
        var hits = new List<WebHit>();
        var w = await http.GetFromJsonAsync<JsonElement>(
            $"https://{lang}.wikipedia.org/w/api.php?action=query&list=search&srsearch={Uri.EscapeDataString(query)}&srlimit={limit}&format=json&utf8=1", ct);
        var wikiItems = new List<(string Title, string Snippet)>();
        if (w.TryGetProperty("query", out var qp) && qp.TryGetProperty("search", out var arr))
        {
            foreach (var item in arr.EnumerateArray().Take(limit))
            {
                var title = item.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                var raw = item.TryGetProperty("snippet", out var s) ? s.GetString() ?? "" : "";
                var snip = WebUtility.HtmlDecode(Regex.Replace(raw, "<[^>]+>", "")).Trim();
                if (title.Length > 3) wikiItems.Add((Title: title, Snippet: snip));
            }
        }

        var extracts = new Dictionary<string, string>();
        var topTitles = wikiItems.Take(3).Select(x => x.Title).ToList();
        if (topTitles.Count > 0)
        {
            try
            {
                var ex = await http.GetFromJsonAsync<JsonElement>(
                    $"https://{lang}.wikipedia.org/w/api.php?action=query&prop=extracts&explaintext&redirects=1&titles={Uri.EscapeDataString(string.Join("|", topTitles))}&format=json&utf8=1", ct);
                if (ex.TryGetProperty("query", out var qx) && qx.TryGetProperty("pages", out var pages))
                    foreach (var p in pages.EnumerateObject())
                        if (p.Value.TryGetProperty("extract", out var xt) && xt.GetString() is { Length: > 60 } ext)
                            extracts[p.Value.TryGetProperty("title", out var pt) ? pt.GetString() ?? "" : ""] = ext;
            }
            catch { }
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
}
