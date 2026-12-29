using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AEI.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace AEI.Api;

// Gateway de IA: a cadeia de LLMs é dirigida pela tabela AiProviders (admin
// define ordem por Priority, enable/disable, budget mensal). Se a BD falhar,
// cai na cadeia por defeito (Gemini env → Ollama local → Pollinations) —
// a app nunca fica sem tentativa de síntese.
// Cada provider tem adapter por nome: "gemini" | "ollama" | "pollinations".
// Providers sem adapter (ex.: "manual") são saltados com LastError diagnóstico.
public static class AiGateway
{
    record LlmProvider(string Name, string Kind, string? Endpoint, string? Model,
        string? SecretRef, int Priority, bool Enabled,
        long? MonthlyTokenBudget, long TokensUsedThisMonth);

    // Completa um prompt. Devolve (texto, provider) — provider fica registado
    // para auditoria e aprendizagem. Cache Redis 24h: mesmo prompt → mesma
    // resposta (LLM local é lento em CPU).
    public static async Task<(string? Text, string Provider)> CompleteAsync(
        AeiDbContext? db, IHttpClientFactory hf, IDistributedCache cache, string prompt)
    {
        var llmKey = "aei:llm:resp:" + Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(prompt)))[..24];
        var cached = await cache.GetStringAsync(llmKey);
        if (cached != null) return (cached, "cache");

        var providers = await LoadProviders(db, cache);
        foreach (var p in providers)
        {
            if (p.Kind == "embedding") continue; // providers de embedding não são LLMs
            // budget 0/NULL = sem limite; só corta quando há teto real definido
            if (p.MonthlyTokenBudget is { } mb && mb > 0 && p.TokensUsedThisMonth >= mb)
                continue; // budget mensal esgotado → próximo provider

            var (text, err) = await TryProvider(hf, p, prompt);
            if (text != null)
            {
                await cache.SetStringAsync(llmKey, text,
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24) });
                await RecordUsage(db, p, null, EstimateTokens(prompt, text));
                return (text, p.Name);
            }
            await RecordUsage(db, p, err, 0);
        }
        return (null, "none");
    }

    // Cadeia por defeito quando a BD está indisponível — replica o comportamento
    // anterior hardcoded para a app nunca ficar sem LLM.
    static List<LlmProvider> DefaultChain()
    {
        var list = new List<LlmProvider>
        {
            new("gemini", "cloud", null, Environment.GetEnvironmentVariable("AEI_GEMINI_MODEL") ?? "gemini-3-flash-preview", null, 10, true, null, 0),
        };
        // Ollama local: 1.5b rápido → instruct 4b → qwen3:4b (o adapter tenta os três por ordem)
        list.Add(new("ollama-local", "local", "http://localhost:11434", null, null, 20, true, null, 0));
        list.Add(new("pollinations", "cloud", null, "openai-fast", null, 30, true, null, 0));
        return list;
    }

    static async Task<List<LlmProvider>> LoadProviders(AeiDbContext? db, IDistributedCache cache)
    {
        if (db == null) return DefaultChain();
        try
        {
            // providers mudam raramente — cache 60s chega
            var raw = await cache.GetStringAsync("aei:ai-gateway:providers");
            if (raw != null)
            {
                var cachedList = JsonSerializer.Deserialize<List<LlmProvider>>(raw);
                if (cachedList is { Count: > 0 }) return cachedList;
            }
            var rows = await db.AiProviders.Where(p => p.Enabled).OrderBy(p => p.Priority).ToListAsync();
            var list = rows.Select(r => new LlmProvider(
                r.Name, r.Kind, r.Endpoint, r.Model, r.SecretRef, r.Priority, r.Enabled,
                r.MonthlyTokenBudget, r.TokensUsedThisMonth)).ToList();
            if (list.Count == 0) return DefaultChain();
            await cache.SetStringAsync("aei:ai-gateway:providers", JsonSerializer.Serialize(list),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });
            return list;
        }
        catch { return DefaultChain(); } // BD em baixo → cadeia por defeito
    }

    static async Task<(string? Text, string? Error)> TryProvider(
        IHttpClientFactory hf, LlmProvider p, string prompt)
    {
        var name = p.Name.ToLowerInvariant();
        try
        {
            if (name.Contains("gemini"))
                return await TryGemini(hf, p, prompt);
            if (name.Contains("ollama"))
                return await TryOllama(hf, p, prompt);
            if (name.Contains("pollinations"))
                return await TryPollinations(hf, p, prompt);
            return (null, "sem adapter para este provider");
        }
        catch (Exception ex) { return (null, ex.Message[..Math.Min(200, ex.Message.Length)]); }
    }

    static string? ResolveKey(AeiDbContext? _unused, LlmProvider p) =>
        !string.IsNullOrWhiteSpace(p.SecretRef)
            ? Environment.GetEnvironmentVariable(p.SecretRef)
            : null;

    static async Task<(string?, string?)> TryGemini(IHttpClientFactory hf, LlmProvider p, string prompt)
    {
        var key = ResolveKey(null, p)
               ?? Environment.GetEnvironmentVariable("AEI_GEMINI_API_KEY")
               ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
               ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY");
        if (string.IsNullOrWhiteSpace(key)) return (null, "sem API key Gemini");
        var model = p.Model ?? "gemini-3-flash-preview";

        var http = hf.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(30);
        var body = JsonSerializer.Serialize(new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            // gemini-3 é "thinking": 2048 garante resposta completa + citações
            generationConfig = new { temperature = 0.2, maxOutputTokens = 2048 }
        });
        var resp = await http.PostAsync(
            $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={key}",
            new StringContent(body, Encoding.UTF8, "application/json"));
        if (!resp.IsSuccessStatusCode) return (null, $"HTTP {(int)resp.StatusCode}");
        var j = await resp.Content.ReadFromJsonAsync<JsonElement>();
        var txt = j.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
        return string.IsNullOrWhiteSpace(txt) ? (null, "resposta vazia") : (txt.Trim(), null);
    }

    static async Task<(string?, string?)> TryOllama(IHttpClientFactory hf, LlmProvider p, string prompt)
    {
        var endpoint = p.Endpoint ?? "http://localhost:11434";
        // modelo da BD primeiro; se vazio/indisponível tenta a cadeia local conhecida
        var models = p.Model != null
            ? new[] { p.Model, "qwen2.5-coder:1.5b", "qwen3:4b-instruct-2507-q4_K_M", "qwen3:4b" }.Distinct().ToArray()
            : new[] { "qwen2.5-coder:1.5b", "qwen3:4b-instruct-2507-q4_K_M", "qwen3:4b" };

        var lastErr = "ollama indisponível";
        foreach (var model in models)
        {
            try
            {
                var http = hf.CreateClient();
                http.Timeout = TimeSpan.FromSeconds(90);
                var resp = await http.PostAsync($"{endpoint}/api/generate",
                    JsonContent.Create(new
                    {
                        model, prompt, stream = false, think = false,
                        options = new { temperature = 0.2, num_predict = 350 }
                    }));
                if (!resp.IsSuccessStatusCode) { lastErr = $"HTTP {(int)resp.StatusCode}"; continue; }
                var j = await resp.Content.ReadFromJsonAsync<JsonElement>();
                var txt = j.TryGetProperty("response", out var r) ? r.GetString()?.Trim() : null;
                if (!string.IsNullOrWhiteSpace(txt) && txt.Length > 30) return (txt, null);
                lastErr = "resposta vazia/curta";
            }
            catch (Exception ex) { lastErr = ex.Message[..Math.Min(120, ex.Message.Length)]; }
        }
        return (null, lastErr);
    }

    static async Task<(string?, string?)> TryPollinations(IHttpClientFactory hf, LlmProvider p, string prompt)
    {
        var http = hf.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(40);
        var resp = await http.PostAsync("https://text.pollinations.ai/",
            JsonContent.Create(new { messages = new[] { new { role = "user", content = prompt } }, model = p.Model ?? "openai-fast" }));
        if (!resp.IsSuccessStatusCode) return (null, $"HTTP {(int)resp.StatusCode}");
        var txt = (await resp.Content.ReadAsStringAsync()).Trim();
        return txt.Length > 30 ? (txt, null) : (null, "resposta vazia/curta");
    }

    // Embeddings: mesma filosofia — providers Kind="embedding" da BD,
    // fallback Ollama nomic-embed-text local. Cache Redis 7 dias.
    public static async Task<float[]?> EmbedAsync(
        AeiDbContext? db, IHttpClientFactory hf, IDistributedCache cache, string text)
    {
        var embKey = "aei:embed:" + Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..24];
        var cachedEmb = await cache.GetStringAsync(embKey);
        if (cachedEmb != null)
            try { return JsonSerializer.Deserialize<float[]>(cachedEmb); } catch { }

        var providers = await LoadEmbeddingProviders(db, cache);
        foreach (var p in providers)
        {
            var vec = await TryEmbed(hf, p, text);
            if (vec != null)
            {
                await cache.SetStringAsync(embKey, JsonSerializer.Serialize(vec),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7) });
                return vec;
            }
        }
        return null;
    }

    static async Task<List<LlmProvider>> LoadEmbeddingProviders(AeiDbContext? db, IDistributedCache cache)
    {
        var fallback = new List<LlmProvider>
        {
            new("ollama-embed", "embedding", "http://localhost:11434", "nomic-embed-text", null, 10, true, null, 0),
        };
        if (db == null) return fallback;
        try
        {
            var raw = await cache.GetStringAsync("aei:ai-gateway:embed-providers");
            if (raw != null)
            {
                var cachedList = JsonSerializer.Deserialize<List<LlmProvider>>(raw);
                if (cachedList is { Count: > 0 }) return cachedList;
            }
            var rows = await db.AiProviders
                .Where(p => p.Enabled && (p.Kind == "embedding" || p.Name.Contains("embed")))
                .OrderBy(p => p.Priority).ToListAsync();
            var list = rows.Select(r => new LlmProvider(
                r.Name, r.Kind, r.Endpoint, r.Model, r.SecretRef, r.Priority, r.Enabled,
                r.MonthlyTokenBudget, r.TokensUsedThisMonth)).ToList();
            if (list.Count == 0) return fallback;
            await cache.SetStringAsync("aei:ai-gateway:embed-providers", JsonSerializer.Serialize(list),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) });
            return list;
        }
        catch { return fallback; }
    }

    static async Task<float[]?> TryEmbed(IHttpClientFactory hf, LlmProvider p, string text)
    {
        var name = p.Name.ToLowerInvariant();
        var endpoint = p.Endpoint ?? "http://localhost:11434";
        try
        {
            if (name.Contains("ollama") || endpoint.Contains("11434"))
            {
                var http = hf.CreateClient();
                http.Timeout = TimeSpan.FromSeconds(20);
                var resp = await http.PostAsync($"{endpoint}/api/embed",
                    JsonContent.Create(new { model = p.Model ?? "nomic-embed-text", input = text.Length > 2000 ? text[..2000] : text }));
                if (!resp.IsSuccessStatusCode) return null;
                var j = await resp.Content.ReadFromJsonAsync<JsonElement>();
                if (!j.TryGetProperty("embeddings", out var arr) || arr.GetArrayLength() == 0) return null;
                return arr[0].EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
            }
            // provider de embedding desconhecido → sem adapter ainda
            return null;
        }
        catch { return null; }
    }

    static long EstimateTokens(string prompt, string answer) => (prompt.Length + answer.Length) / 4;

    // actualiza LastUsedAt/LastError/TokensUsedThisMonth — melhor esforço,
    // nunca bloqueia nem falha a resposta ao utilizador
    static async Task RecordUsage(AeiDbContext? db, LlmProvider p, string? error, long tokens)
    {
        if (db == null) return;
        try
        {
            var row = await db.AiProviders.FirstOrDefaultAsync(x => x.Name == p.Name);
            if (row == null) return;
            row.LastUsedAt = DateTime.UtcNow;
            row.LastError = error;
            row.TokensUsedThisMonth += tokens;
            await db.SaveChangesAsync();
        }
        catch { /* diagnóstico — não crítico */ }
    }
}
