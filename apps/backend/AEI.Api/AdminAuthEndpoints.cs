using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
// Usings explícitos: o ficheiro é fonte-ligado nos testes de integração
// (projecto sem Web SDK/implicit usings) — ver AEI.IntegrationTests.csproj.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace AEI.Api;

/// <summary>
/// Login administrativo mínimo (§2.2 da spec FUNCTIONAL_SPECIFICATION:
/// acesso por credencial, sem registo público). Credenciais e segredo vêm
/// da configuração (env `Admin__Email` / `Admin__Password` / `Admin__Secret`)
/// — nunca em código ou ficheiros versionados. O token é um HMAC-SHA256
/// stateless (payload assinado); a autorização real continua no backend —
/// toda futura acção administrativa deve validar este token.
/// Anti brute-force: janela fixa por IP (`Admin:LoginMaxAttempts` dentro de
/// `Admin:LoginWindowSeconds`, por omissão 5/60s) → 429; o sucesso limpa a
/// contagem do IP.
/// </summary>
public static class AdminAuthEndpoints
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(12);

    public static void MapAdminAuth(this WebApplication app)
    {
        // Instância por app (não estática): cada host de teste tem a sua
        // janela e não há estado partilhado entre execuções.
        var throttle = new LoginThrottle();

        app.MapPost("/api/admin/login", (AdminLoginRequest req, IConfiguration config, HttpContext ctx) =>
        {
            if (throttle.IsLimited(config, ctx, out var retryAfterSeconds))
            {
                ctx.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
                return Results.Json(
                    new { error = "Demasiadas tentativas de login. Tente novamente mais tarde." },
                    statusCode: StatusCodes.Status429TooManyRequests);
            }

            var email = config["Admin:Email"];
            var password = config["Admin:Password"];
            var secret = config["Admin:Secret"];

            if (string.IsNullOrWhiteSpace(email)
                || string.IsNullOrWhiteSpace(password)
                || string.IsNullOrWhiteSpace(secret))
            {
                // Sem credenciais configuradas não há login (nada de defaults fracos).
                return Results.Json(
                    new { error = "Login administrativo não configurado neste ambiente." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            var emailOk = FixedEquals(req.Email?.Trim(), email);
            var passwordOk = FixedEquals(req.Password, password);
            if (!emailOk || !passwordOk)
            {
                return Results.Json(
                    new { error = "E-mail ou senha inválidos." },
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            throttle.Clear(ctx); // sucesso → nova janela limpa para este IP

            var role = config["Admin:Role"] ?? "admin";
            var fullName = config["Admin:FullName"] ?? email;
            var token = IssueToken(secret, email, role);

            return Results.Ok(new
            {
                token,
                user = new { email, fullName, role },
            });
        });
    }

    /// <summary>
    /// Janela fixa de tentativas de login por IP. Falhas e sucessos contam
    /// (sucesso limpa); ao exceder o máximo responde-se 429 antes de
    /// qualquer verificação de credenciais — sem feedback sobre a senha.
    /// </summary>
    private sealed class LoginThrottle
    {
        private readonly ConcurrentDictionary<string, Window> _windows = new();

        private sealed record Window(DateTimeOffset Start, int Count);

        public bool IsLimited(IConfiguration config, HttpContext ctx, out int retryAfterSeconds)
        {
            var max = ReadPositiveInt(config["Admin:LoginMaxAttempts"], fallback: 5);
            var windowSeconds = ReadPositiveInt(config["Admin:LoginWindowSeconds"], fallback: 60);
            var now = DateTimeOffset.UtcNow;
            var key = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            if (_windows.Count > 512) Prune(now, windowSeconds);

            var window = _windows.GetOrAdd(key, _ => new Window(now, 0));
            if (now - window.Start > TimeSpan.FromSeconds(windowSeconds))
            {
                window = new Window(now, 0);
                _windows[key] = window;
            }

            if (window.Count >= max)
            {
                retryAfterSeconds = Math.Max(
                    1, (int)Math.Ceiling((window.Start.AddSeconds(windowSeconds) - now).TotalSeconds));
                return true;
            }

            _windows[key] = new Window(window.Start, window.Count + 1);
            retryAfterSeconds = 0;
            return false;
        }

        public void Clear(HttpContext ctx)
        {
            var key = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            _windows.TryRemove(key, out _);
        }

        private static int ReadPositiveInt(string? raw, int fallback) =>
            int.TryParse(raw, out var value) && value > 0 ? value : fallback;

        /// <summary>Limita a memória: remove janelas já expiradas.</summary>
        private void Prune(DateTimeOffset now, int windowSeconds)
        {
            foreach (var pair in _windows)
            {
                if (now - pair.Value.Start > TimeSpan.FromSeconds(windowSeconds))
                    _windows.TryRemove(pair.Key, out _);
            }
        }
    }

    /// <summary>Emite o token assinado (payload em base64url + HMAC-SHA256).</summary>
    public static string IssueToken(string secret, string email, string role)
    {
        var expiresAt = DateTimeOffset.UtcNow.Add(TokenLifetime).ToUnixTimeSeconds();
        var payload = JsonSerializer.Serialize(new { email, role, exp = expiresAt });
        var payloadB64 = Base64Url(Encoding.UTF8.GetBytes(payload));
        var signature = Sign(secret, payloadB64);
        return $"{payloadB64}.{signature}";
    }

    /// <summary>
    /// Valida um token de administrador — usar nos endpoints administrativos
    /// futuros (autorização no servidor, nunca só no frontend).
    /// </summary>
    public static bool IsAdminToken(string? token, string secret)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        var parts = token.Split('.');
        if (parts.Length != 2) return false;

        var expected = Sign(secret, parts[0]);
        if (!FixedEquals(parts[1], expected)) return false;

        try
        {
            var json = Encoding.UTF8.GetString(Base64UrlDecode(parts[0]));
            using var doc = JsonDocument.Parse(json);
            var exp = doc.RootElement.GetProperty("exp").GetInt64();
            return exp >= DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
        catch
        {
            return false;
        }
    }

    private static string Sign(string secret, string payloadB64)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Base64Url(hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadB64)));
    }

    /// <summary>Comparação em tempo fixo (anti timing-attack) dos secrets.</summary>
    private static bool FixedEquals(string? a, string? b)
    {
        if (a is null || b is null) return false;
        var bytesA = Encoding.UTF8.GetBytes(a);
        var bytesB = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }
}

public record AdminLoginRequest(string? Email, string? Password);
