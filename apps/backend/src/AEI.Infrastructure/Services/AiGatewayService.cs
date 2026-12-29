using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AEI.Application.Common.Interfaces;
using AEI.Domain.Research;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Services;

/// <summary>
/// Gateway de IA — port do AiGateway do backend legado. A cadeia de LLMs
/// é dirigida pela tabela AiProviders (Priority, Enabled, budget mensal);
/// sem providers na BD cai na cadeia por defeito (Gemini env → Ollama →
/// Pollinations). Cache ICacheService 24h em respostas e 7 dias em
/// embeddings; providers mudam raramente → cache 60s.
/// </summary>
public sealed class AiGatewayService(
    AeiDbContext db,
    IHttpClientFactory httpFactory,
    ICacheService cache,
    ILogger<AiGatewayService> logger) : IAiGateway
{
    private sealed record ProviderRow(
        string Name, string Kind, string? Endpoint, string? Model,
        string? SecretRef, int Priority, bool Enabled,
        long? MonthlyTokenBudget, long TokensUsedThisMonth);

    public async Task<(string? Text, string Provider)> CompleteAsync(
        string prompt, CancellationToken cancellationToken = default)
    {
        var llmKey = "aei:llm:resp:" + Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(prompt)))[..24];
        var cached = await cache.GetAsync<string>(llmKey, cancellationToken);
        if (cached != null) return (cached, "cache");

        var providers = await LoadProvidersAsync(cancellationToken);
        foreach (var p in providers)
        {
            if (p.Kind == "embedding") continue;
            if (p.MonthlyTokenBudget is { } mb && mb > 0 && p.TokensUsedThisMonth >= mb)
                continue;

            var (text, err) = await TryProviderAsync(p, prompt, cancellationToken);
            if (text != null)
            {
                await cache.SetAsync(llmKey, text,
                    TimeSpan.FromHours(24), cancellationToken);
                await RecordUsageAsync(p, null, EstimateTokens(prompt, text), cancellationToken);
                return (text, p.Name);
            }
            await RecordUsageAsync(p, err, 0, cancellationToken);
        }
        return (null, "none");
    }

    private static List<ProviderRow> DefaultChain() =>
    [
        new("gemini", "cloud", null,
            Environment.GetEnvironmentVariable("AEI_GEMINI_MODEL") ?? "gemini-3-flash-preview",
            null, 10, true, null, 0),
        new("ollama-local", "local", "http://localhost:11434", null, null, 20, true, null, 0),
        new("pollinations", "cloud", null, "openai-fast", null, 30, true, null, 0),
    ];

    private async Task<List<ProviderRow>> LoadProvidersAsync(CancellationToken ct)
    {
        const string cacheKey = "aei:ai-gateway:providers";
        try
        {
            var cached = await cache.GetAsync<List<ProviderRow>>(cacheKey, ct);
            if (cached is { Count: > 0 }) return cached;

            var rows = await db.AiProviders.AsNoTracking()
                .Where(p => p.Enabled).OrderBy(p => p.Priority).ToListAsync(ct);
            var list = rows.Select(r => new ProviderRow(
                r.Name, r.Kind, r.Endpoint, r.Model, r.SecretRef, r.Priority,
                r.Enabled, r.MonthlyTokenBudget, r.TokensUsedThisMonth)).ToList();
            if (list.Count == 0) return DefaultChain();

            await cache.SetAsync(cacheKey, list, TimeSpan.FromSeconds(60), ct);
            return list;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AiGateway: BD indisponível — cadeia por defeito");
            return DefaultChain();
        }
    }

    private async Task<(string? Text, string? Error)> TryProviderAsync(
        ProviderRow p, string prompt, CancellationToken ct)
    {
        var name = p.Name.ToLowerInvariant();
        try
        {
            if (name.Contains("gemini")) return await TryGeminiAsync(p, prompt, ct);
            if (name.Contains("ollama")) return await TryOllamaAsync(p, prompt, ct);
            if (name.Contains("pollinations")) return await TryPollinationsAsync(p, prompt, ct);
            return (null, "sem adapter para este provider");
        }
        catch (Exception ex)
        {
            return (null, ex.Message[..Math.Min(200, ex.Message.Length)]);
        }
    }

    private static string? ResolveKey(ProviderRow p) =>
        !string.IsNullOrWhiteSpace(p.SecretRef)
            ? Environment.GetEnvironmentVariable(p.SecretRef)
            : null;

    private async Task<(string?, string?)> TryGeminiAsync(ProviderRow p, string prompt, CancellationToken ct)
    {
        var key = ResolveKey(p)
               ?? Environment.GetEnvironmentVariable("AEI_GEMINI_API_KEY")
               ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
               ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY");
        if (string.IsNullOrWhiteSpace(key)) return (null, "sem API key Gemini");
        var model = p.Model ?? "gemini-3-flash-preview";

        var http = httpFactory.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(30);
        var body = JsonSerializer.Serialize(new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            generationConfig = new { temperature = 0.2, maxOutputTokens = 2048 }
        });
        var resp = await http.PostAsync(
            $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={key}",
            new StringContent(body, Encoding.UTF8, "application/json"), ct);
        if (!resp.IsSuccessStatusCode) return (null, $"HTTP {(int)resp.StatusCode}");
        var j = await resp.Content.ReadFromJsonAsync<JsonElement>(ct);
        var txt = j.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
        return string.IsNullOrWhiteSpace(txt) ? (null, "resposta vazia") : (txt.Trim(), null);
    }

    private async Task<(string?, string?)> TryOllamaAsync(ProviderRow p, string prompt, CancellationToken ct)
    {
        var endpoint = p.Endpoint ?? "http://localhost:11434";
        var models = p.Model != null
            ? new[] { p.Model, "qwen2.5-coder:1.5b", "qwen3:4b-instruct-2507-q4_K_M", "qwen3:4b" }.Distinct().ToArray()
            : new[] { "qwen2.5-coder:1.5b", "qwen3:4b-instruct-2507-q4_K_M", "qwen3:4b" };

        var lastErr = "ollama indisponível";
        foreach (var model in models)
        {
            try
            {
                var http = httpFactory.CreateClient();
                http.Timeout = TimeSpan.FromSeconds(90);
                var resp = await http.PostAsync($"{endpoint}/api/generate",
                    JsonContent.Create(new
                    {
                        model, prompt, stream = false, think = false,
                        options = new { temperature = 0.2, num_predict = 350 }
                    }), ct);
                if (!resp.IsSuccessStatusCode) { lastErr = $"HTTP {(int)resp.StatusCode}"; continue; }
                var j = await resp.Content.ReadFromJsonAsync<JsonElement>(ct);
                var txt = j.TryGetProperty("response", out var r) ? r.GetString()?.Trim() : null;
                if (!string.IsNullOrWhiteSpace(txt) && txt.Length > 30) return (txt, null);
                lastErr = "resposta vazia/curta";
            }
            catch (Exception ex) { lastErr = ex.Message[..Math.Min(120, ex.Message.Length)]; }
        }
        return (null, lastErr);
    }

    private async Task<(string?, string?)> TryPollinationsAsync(ProviderRow p, string prompt, CancellationToken ct)
    {
        var http = httpFactory.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(40);
        var resp = await http.PostAsync("https://text.pollinations.ai/",
            JsonContent.Create(new { messages = new[] { new { role = "user", content = prompt } }, model = p.Model ?? "openai-fast" }), ct);
        if (!resp.IsSuccessStatusCode) return (null, $"HTTP {(int)resp.StatusCode}");
        var txt = (await resp.Content.ReadAsStringAsync(ct)).Trim();
        return txt.Length > 30 ? (txt, null) : (null, "resposta vazia/curta");
    }

    public async Task<EmbedResult> EmbedAsync(string text, CancellationToken cancellationToken = default)
    {
        var embKey = "aei:embed:" + Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..24];
        var cachedEmb = await cache.GetAsync<EmbedResult>(embKey, cancellationToken);
        if (cachedEmb != null) return cachedEmb;

        var providers = await LoadEmbeddingProvidersAsync(cancellationToken);
        foreach (var p in providers)
        {
            var result = await TryEmbedAsync(p, text, cancellationToken);
            if (result.Vector != null)
            {
                await cache.SetAsync(embKey, result, TimeSpan.FromDays(7), cancellationToken);
                return result;
            }
        }
        return new EmbedResult(null, "");
    }

    private async Task<List<ProviderRow>> LoadEmbeddingProvidersAsync(CancellationToken ct)
    {
        const string cacheKey = "aei:ai-gateway:embed-providers";
        var fallback = new List<ProviderRow>
        {
            new("ollama-embed", "embedding", "http://localhost:11434", "nomic-embed-text", null, 10, true, null, 0),
        };
        try
        {
            var cached = await cache.GetAsync<List<ProviderRow>>(cacheKey, ct);
            if (cached is { Count: > 0 }) return cached;

            var rows = await db.AiProviders.AsNoTracking()
                .Where(p => p.Enabled && (p.Kind == "embedding" || p.Name.Contains("embed")))
                .OrderBy(p => p.Priority).ToListAsync(ct);
            var list = rows.Select(r => new ProviderRow(
                r.Name, r.Kind, r.Endpoint, r.Model, r.SecretRef, r.Priority,
                r.Enabled, r.MonthlyTokenBudget, r.TokensUsedThisMonth)).ToList();
            if (list.Count == 0) return fallback;

            await cache.SetAsync(cacheKey, list, TimeSpan.FromSeconds(60), ct);
            return list;
        }
        catch { return fallback; }
    }

    private async Task<EmbedResult> TryEmbedAsync(ProviderRow p, string text, CancellationToken ct)
    {
        var name = p.Name.ToLowerInvariant();
        var endpoint = p.Endpoint ?? "http://localhost:11434";
        var model = p.Model ?? "nomic-embed-text";
        try
        {
            if (name.Contains("ollama") || endpoint.Contains("11434"))
            {
                var http = httpFactory.CreateClient();
                http.Timeout = TimeSpan.FromSeconds(20);
                var resp = await http.PostAsync($"{endpoint}/api/embed",
                    JsonContent.Create(new { model, input = text.Length > 2000 ? text[..2000] : text }), ct);
                if (!resp.IsSuccessStatusCode) return new EmbedResult(null, "");
                var j = await resp.Content.ReadFromJsonAsync<JsonElement>(ct);
                if (!j.TryGetProperty("embeddings", out var arr) || arr.GetArrayLength() == 0)
                    return new EmbedResult(null, "");
                var vec = arr[0].EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
                return new EmbedResult(vec, model);
            }
            return new EmbedResult(null, "");
        }
        catch { return new EmbedResult(null, ""); }
    }

    private static long EstimateTokens(string prompt, string answer) => (prompt.Length + answer.Length) / 4;

    private async Task RecordUsageAsync(ProviderRow p, string? error, long tokens, CancellationToken ct)
    {
        try
        {
            var row = await db.AiProviders.FirstOrDefaultAsync(x => x.Name == p.Name, ct);
            if (row == null) return;
            row.RecordUsage(tokens, error, DateTime.UtcNow);
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "AiGateway: falha ao registar uso do provider {Provider}", p.Name);
        }
    }
}
