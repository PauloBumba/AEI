using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AEI.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AEI.IntegrationTests.Identity;

/// <summary>
/// Fluxo de convite de acesso — port do padrão InfraControl:
/// admin emite convite → link/token → preview → aceite (provisiona
/// conta INACTIVA) → activação (define password) → login.
/// Recusa e token errado são cobertos; registo directo não existe.
/// </summary>
[Collection("AeiApi")]
public sealed class AuthenticationIntegrationTests(AeiWebApplicationFactory factory)
{
    private HttpClient CreateClient() => factory.CreateClient(
        new WebApplicationFactoryClientOptions { HandleCookies = true });

    private static async Task<JsonDocument> ReadEnvelopeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body);
    }

    private static async Task<JsonElement> DataAsync(HttpResponseMessage response)
    {
        using var envelope = await ReadEnvelopeAsync(response);
        return envelope.RootElement.GetProperty("data").Clone();
    }

    private async Task<HttpClient> LoginAdminAsync()
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@aei.test",
            password = "Admin@123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return client;
    }

    /// <summary>Emite convite como admin — devolve (id, token).</summary>
    private async Task<(Guid Id, string Token)> CreateInviteAsync(
        HttpClient admin, string email, params string[] roles)
    {
        var response = await admin.PostAsJsonAsync("/api/v1/users/invites", new
        {
            email,
            roles = roles.Length > 0 ? roles : new[] { "Viewer" }
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await DataAsync(response);
        return (data.GetProperty("id").GetGuid(), data.GetProperty("token").GetString()!);
    }

    /// <summary>Ciclo completo: preview → accept → activate → login OK.</summary>
    private async Task<(Guid InviteId, string Token, string Email)> ProvisionUserAsync(
        HttpClient admin, string email, string password = "Senha@123", params string[] roles)
    {
        var (inviteId, token) = await CreateInviteAsync(admin, email, roles);

        var preview = await admin.GetAsync($"/api/v1/invites/{inviteId}?token={token}");
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);

        var accept = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        var activate = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/activate", new
        {
            token,
            password,
            displayName = "Utilizador Convite"
        });
        Assert.Equal(HttpStatusCode.OK, activate.StatusCode);

        return (inviteId, token, email);
    }

    [Fact]
    public async Task Invite_Accept_Activate_Login_Me_Returns_User_With_Roles()
    {
        var admin = await LoginAdminAsync();
        var email = $"user-{Guid.NewGuid():N}@aei.test";

        await ProvisionUserAsync(admin, email, roles: "Operator");

        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var loginData = await DataAsync(login);
        Assert.Equal(email, loginData.GetProperty("user").GetProperty("email").GetString());
        Assert.Equal("Utilizador Convite", loginData.GetProperty("user")
            .GetProperty("displayName").GetString());
        Assert.Contains("Operator", loginData.GetProperty("user")
            .GetProperty("roles").EnumerateArray().Select(r => r.GetString()));

        var me = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var meData = await DataAsync(me);
        Assert.Equal(email, meData.GetProperty("email").GetString());
        Assert.Contains("Operator", meData.GetProperty("roles").EnumerateArray()
            .Select(r => r.GetString()));
    }

    [Fact]
    public async Task Accepted_But_Not_Activated_Cannot_Login()
    {
        var admin = await LoginAdminAsync();
        var email = $"pending-{Guid.NewGuid():N}@aei.test";
        var (inviteId, token) = await CreateInviteAsync(admin, email);

        var accept = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        // Conta provisionada mas sem password → login falha.
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Qualquer@123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Activate_Without_Accept_Fails()
    {
        var admin = await LoginAdminAsync();
        var email = $"noaccept-{Guid.NewGuid():N}@aei.test";
        var (inviteId, token) = await CreateInviteAsync(admin, email);

        var activate = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/activate", new
        {
            token,
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.Conflict, activate.StatusCode);
    }

    [Fact]
    public async Task Accept_With_Wrong_Token_Returns_401()
    {
        var admin = await LoginAdminAsync();
        var email = $"wrongtok-{Guid.NewGuid():N}@aei.test";
        var (inviteId, _) = await CreateInviteAsync(admin, email);

        var accept = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new
        {
            token = "token-errado"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, accept.StatusCode);
    }

    [Fact]
    public async Task Reject_Invite_Makes_It_Terminal()
    {
        var admin = await LoginAdminAsync();
        var email = $"reject-{Guid.NewGuid():N}@aei.test";
        var (inviteId, token) = await CreateInviteAsync(admin, email);

        var reject = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/reject", new { token });
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);

        // Aceite posterior → 409 (convite já decidido).
        var accept = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token });
        Assert.Equal(HttpStatusCode.Conflict, accept.StatusCode);

        // Preview mostra o estado terminal.
        var preview = await admin.GetAsync($"/api/v1/invites/{inviteId}?token={token}");
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        var previewData = await DataAsync(preview);
        Assert.Equal("rejected", previewData.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Preview_With_Wrong_Token_Returns_404()
    {
        var admin = await LoginAdminAsync();
        var email = $"preview-{Guid.NewGuid():N}@aei.test";
        var (inviteId, _) = await CreateInviteAsync(admin, email);

        var preview = await admin.GetAsync($"/api/v1/invites/{inviteId}?token=errado");
        Assert.Equal(HttpStatusCode.NotFound, preview.StatusCode);
    }

    [Fact]
    public async Task Login_With_Wrong_Password_Returns_401()
    {
        var admin = await LoginAdminAsync();
        var email = $"wrong-{Guid.NewGuid():N}@aei.test";
        await ProvisionUserAsync(admin, email);

        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Errada@123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        using var envelope = await ReadEnvelopeAsync(login);
        Assert.False(envelope.RootElement.GetProperty("isSuccess").GetBoolean());
        Assert.Contains("Credenciais inválidas.",
            envelope.RootElement.GetProperty("errors").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Login_With_Unknown_Email_Returns_Same_401()
    {
        var client = CreateClient();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = $"ghost-{Guid.NewGuid():N}@aei.test",
            password = "Qualquer@123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Me_Without_Auth_Returns_401()
    {
        var client = factory.CreateClient(); // sem HandleCookies → sem sessão

        var me = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Logout_Revokes_Cookie()
    {
        var admin = await LoginAdminAsync();
        var email = $"logout-{Guid.NewGuid():N}@aei.test";
        await ProvisionUserAsync(admin, email);

        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var logout = await client.PostAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

        var me = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Bootstrap_Creates_Admin_From_Configuration()
    {
        var client = CreateClient();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@aei.test",
            password = "Admin@123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var loginData = await DataAsync(login);
        var roles = loginData.GetProperty("user").GetProperty("roles")
            .EnumerateArray().Select(r => r.GetString());
        Assert.Contains("Admin", roles);
    }
}
