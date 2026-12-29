using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AEI.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace AEI.IntegrationTests.AdminAuth;

/// <summary>
/// Slice do login administrativo interino do aei-admin (ADR 003):
/// POST /api/admin/login sobre HTTP real num host mínimo (sem BD/broker).
/// Cobre: caminho feliz (token HMAC + utilizador), senha errada → 401 em
/// pt com a mesma resposta de credenciais inexistentes (anti-enumeração),
/// ambiente sem credenciais → 503 honesto, o contrato do token
/// (IsAdminToken aceita o emitido e rejeita adulterado/fora de prazo) e o
/// anti brute-force (janela por IP → 429 com Retry-After).
/// </summary>
public sealed class AdminLoginIntegrationTests
{
    private const string Secret = "segredo-de-teste-suficientemente-longo-0123456789";

    private static async Task<(WebApplication App, HttpClient Client)> StartHostAsync(
        bool withCredentials = true,
        int? loginMaxAttempts = null,
        int? loginWindowSeconds = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        if (withCredentials)
        {
            builder.Configuration["Admin:Email"] = "admin@aei.test";
            builder.Configuration["Admin:Password"] = "Admin@123";
            builder.Configuration["Admin:Secret"] = Secret;
            builder.Configuration["Admin:Role"] = "admin";
            builder.Configuration["Admin:FullName"] = "Administrador Teste";
        }

        if (loginMaxAttempts is not null)
            builder.Configuration["Admin:LoginMaxAttempts"] = loginMaxAttempts.Value.ToString();
        if (loginWindowSeconds is not null)
            builder.Configuration["Admin:LoginWindowSeconds"] = loginWindowSeconds.Value.ToString();

        var app = builder.Build();
        app.MapAdminAuth();
        await app.StartAsync();

        var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        return (app, client);
    }

    [Fact]
    public async Task Login_WithValidCredentials_Returns_Token_And_User()
    {
        var (app, client) = await StartHostAsync();
        await using var _ = app;

        var response = await client.PostAsJsonAsync("/api/admin/login", new
        {
            email = "admin@aei.test",
            password = "Admin@123",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("token").GetString()));

        var user = body.RootElement.GetProperty("user");
        Assert.Equal("admin@aei.test", user.GetProperty("email").GetString());
        Assert.Equal("admin", user.GetProperty("role").GetString());
        Assert.Equal("Administrador Teste", user.GetProperty("fullName").GetString());

        // O token emitido valida no próprio contrato do endpoint.
        var token = body.RootElement.GetProperty("token").GetString();
        Assert.True(AdminAuthEndpoints.IsAdminToken(token, Secret));
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns_401_With_Same_Message_As_Unknown_User()
    {
        var (app, client) = await StartHostAsync();
        await using var _ = app;

        var wrongPassword = await client.PostAsJsonAsync("/api/admin/login", new
        {
            email = "admin@aei.test",
            password = "senha-errada",
        });
        var unknownUser = await client.PostAsJsonAsync("/api/admin/login", new
        {
            email = "nao-existe@aei.test",
            password = "senha-errada",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);

        // Anti-enumeração: a resposta não distingue os dois casos.
        var bodyA = await wrongPassword.Content.ReadAsStringAsync();
        var bodyB = await unknownUser.Content.ReadAsStringAsync();
        Assert.Equal(bodyA, bodyB);
        Assert.Contains("inválidos", bodyA, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_WithoutConfiguredCredentials_Returns_503_Honesto()
    {
        var (app, client) = await StartHostAsync(withCredentials: false);
        await using var _ = app;

        var response = await client.PostAsJsonAsync("/api/admin/login", new
        {
            email = "admin@aei.test",
            password = "Admin@123",
        });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("não configurado", body, StringComparison.Ordinal);
    }

    [Fact]
    public void IssuedToken_IsAccepted_And_Tampered_Is_Rejected()
    {
        var token = AdminAuthEndpoints.IssueToken(Secret, "admin@aei.test", "admin");

        Assert.True(AdminAuthEndpoints.IsAdminToken(token, Secret));
        Assert.False(AdminAuthEndpoints.IsAdminToken(token, "outro-segredo"));
        Assert.False(AdminAuthEndpoints.IsAdminToken(token + "x", Secret));
        Assert.False(AdminAuthEndpoints.IsAdminToken("token-invalido", Secret));
        Assert.False(AdminAuthEndpoints.IsAdminToken(null, Secret));
    }

    [Fact]
    public async Task Login_WithEmptyBody_Returns_401_Sem_Vazar_Detalhes()
    {
        var (app, client) = await StartHostAsync();
        await using var _ = app;

        var response = await client.PostAsync(
            "/api/admin/login",
            new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("inválidos", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Admin@123", body, StringComparison.Ordinal);
        Assert.DoesNotContain(Secret, body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_Exceeds_Attempt_Limit_Returns_429_Antes_Das_Credenciais()
    {
        // Máximo 3 tentativas por janela: as 3 primeiras respondem 401,
        // a 4ª é bloqueada com 429 mesmo com a senha CORRECTA — o throttle
        // não pode revelar se a senha estava certa.
        var (app, client) = await StartHostAsync(loginMaxAttempts: 3);
        await using var _ = app;

        for (var i = 0; i < 3; i++)
        {
            var attempt = await client.PostAsJsonAsync("/api/admin/login",
                new { email = "admin@aei.test", password = "errada" });
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        var blocked = await client.PostAsJsonAsync("/api/admin/login",
            new { email = "admin@aei.test", password = "Admin@123" });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(blocked.Headers.RetryAfter?.ToString()));
        var body = await blocked.Content.ReadAsStringAsync();
        Assert.Contains("Demasiadas tentativas", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Admin@123", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_Throttle_Resets_After_Window_Allows_Success()
    {
        var (app, client) = await StartHostAsync(loginMaxAttempts: 1, loginWindowSeconds: 1);
        await using var _ = app;

        var first = await client.PostAsJsonAsync("/api/admin/login",
            new { email = "admin@aei.test", password = "errada" });
        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/admin/login",
            new { email = "admin@aei.test", password = "Admin@123" });
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);

        await Task.Delay(TimeSpan.FromSeconds(1.3));

        var afterWindow = await client.PostAsJsonAsync("/api/admin/login",
            new { email = "admin@aei.test", password = "Admin@123" });
        Assert.Equal(HttpStatusCode.OK, afterWindow.StatusCode);
        using var doc = JsonDocument.Parse(await afterWindow.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("token").GetString()));
    }
}
