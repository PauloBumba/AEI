using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AEI.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AEI.IntegrationTests.Identity;

/// <summary>
/// Sessões de utilizador — port do padrão InfraControl (ADR-018/020):
/// login cria UserSession + refresh token de uso único rodado; refresh
/// estica o prazo deslizante; logout/revogação derrubam o cookie na hora
/// via ActiveSessionMiddleware; "sair dos outros" e suspensão admin
/// revogam sessões. Auto-serviço: qualquer role gere as PRÓPRIAS sessões.
/// </summary>
[Collection("AeiApi")]
public sealed class SessionIntegrationTests(AeiWebApplicationFactory factory)
{
    private HttpClient CreateClient() => factory.CreateClient(
        new WebApplicationFactoryClientOptions { HandleCookies = true });

    private static async Task<JsonElement> DataAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var envelope = JsonDocument.Parse(body);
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

    /// <summary>Provisiona conta via convite e devolve (email, password).</summary>
    private async Task<string> ProvisionUserAsync(HttpClient admin)
    {
        var email = $"sess-{Guid.NewGuid():N}@aei.test";
        var invite = await admin.PostAsJsonAsync("/api/v1/users/invites", new
        {
            email,
            roles = new[] { "Viewer" }
        });
        var inviteData = await DataAsync(invite);
        var inviteId = inviteData.GetProperty("id").GetGuid();
        var token = inviteData.GetProperty("token").GetString()!;

        Assert.Equal(HttpStatusCode.OK,
            (await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/activate", new
            {
                token,
                password = "Senha@123",
                displayName = "Sessões"
            })).StatusCode);
        return email;
    }

    private static async Task<(string RefreshToken, Guid SessionId)> LoginAsync(HttpClient client, string email)
    {
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var data = await DataAsync(login);
        return (
            data.GetProperty("refreshToken").GetString()!,
            data.GetProperty("user").GetProperty("sessionId").GetGuid());
    }

    [Fact]
    public async Task Login_Returns_RefreshToken_And_Me_Returns_SessionId()
    {
        var admin = await LoginAdminAsync();
        var email = await ProvisionUserAsync(admin);
        var client = CreateClient();

        var (refreshToken, sessionId) = await LoginAsync(client, email);
        Assert.False(string.IsNullOrEmpty(refreshToken));

        var me = await DataAsync(await client.GetAsync("/api/v1/auth/me"));
        Assert.Equal(sessionId, me.GetProperty("sessionId").GetGuid());
        Assert.Equal(email, me.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Refresh_Rotates_Token_And_Old_Token_Dies()
    {
        var admin = await LoginAdminAsync();
        var email = await ProvisionUserAsync(admin);
        var client = CreateClient();
        var (oldToken, _) = await LoginAsync(client, email);

        var refresh = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = oldToken });
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var data = await DataAsync(refresh);
        var newToken = data.GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(oldToken, newToken);

        // O cookie foi re-emitido — a sessão continua válida.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);

        // Replay do token velho → 401 (uso único).
        var replay = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = oldToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        // O novo funciona.
        var second = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = newToken });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    }

    [Fact]
    public async Task Refresh_With_Invalid_Token_Returns_401()
    {
        var client = CreateClient();
        var refresh = await client.PostAsJsonAsync("/api/v1/auth/refresh", new
        {
            refreshToken = Convert.ToBase64String(new byte[64])
        });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Logout_With_RefreshToken_Revokes_Only_That_Session()
    {
        var admin = await LoginAdminAsync();
        var email = await ProvisionUserAsync(admin);

        var clientA = CreateClient();
        var clientB = CreateClient();
        var (tokenA, _) = await LoginAsync(clientA, email);
        var (tokenB, _) = await LoginAsync(clientB, email);

        // Logout de A pelo refresh token — revoga SÓ a sessão de A.
        var logout = await clientA.PostAsJsonAsync("/api/v1/auth/logout", new { refreshToken = tokenA });
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

        // O refresh de A está morto; o de B continua válido.
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await clientA.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokenA })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await clientB.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokenB })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientB.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Sessions_List_Revoke_Others_Keeps_Current_Alive()
    {
        var admin = await LoginAdminAsync();
        var email = await ProvisionUserAsync(admin);

        var clientA = CreateClient();
        var clientB = CreateClient();
        await LoginAsync(clientA, email);
        await LoginAsync(clientB, email);

        // A vê as duas sessões, a sua marcada como actual.
        var list = await DataAsync(await clientA.GetAsync("/api/v1/auth/sessions"));
        var sessions = list.EnumerateArray().ToArray();
        Assert.Equal(2, sessions.Length);
        Assert.Single(sessions, s => s.GetProperty("isCurrent").GetBoolean());

        // "Sair dos outros": a sessão de B morre, a de A fica.
        var others = await clientA.DeleteAsync("/api/v1/auth/sessions/others");
        Assert.Equal(HttpStatusCode.OK, others.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await clientB.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Revoke_Current_Session_Kills_Cookie()
    {
        var admin = await LoginAdminAsync();
        var email = await ProvisionUserAsync(admin);
        var client = CreateClient();
        var (_, sessionId) = await LoginAsync(client, email);

        var revoke = await client.DeleteAsync($"/api/v1/auth/sessions/{sessionId}");
        Assert.Equal(HttpStatusCode.OK, revoke.StatusCode);

        // O middleware recusa o cookie revogado na hora.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Get_Other_Users_Session_Returns_404()
    {
        var admin = await LoginAdminAsync();
        var emailA = await ProvisionUserAsync(admin);
        var emailB = await ProvisionUserAsync(admin);

        var clientA = CreateClient();
        var clientB = CreateClient();
        var (_, sessionA) = await LoginAsync(clientA, emailA);
        await LoginAsync(clientB, emailB);

        // O sid de A não é visível para B — mesmo 404 do inexistente.
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientB.GetAsync($"/api/v1/auth/sessions/{sessionA}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientB.DeleteAsync($"/api/v1/auth/sessions/{sessionA}")).StatusCode);

        // E a sessão de A continua viva.
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Profile_Update_Changes_DisplayName_In_Me()
    {
        var admin = await LoginAdminAsync();
        var email = await ProvisionUserAsync(admin);
        var client = CreateClient();
        await LoginAsync(client, email);

        var update = await client.PutAsJsonAsync("/api/v1/auth/profile", new
        {
            displayName = "Nome Actualizado"
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var me = await DataAsync(await client.GetAsync("/api/v1/auth/me"));
        Assert.Equal("Nome Actualizado", me.GetProperty("displayName").GetString());

        // Nome vazio → 400.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync("/api/v1/auth/profile", new { displayName = "  " })).StatusCode);
    }

    [Fact]
    public async Task Suspend_Admin_Revokes_Live_Sessions_Immediately()
    {
        var admin = await LoginAdminAsync();
        var email = await ProvisionUserAsync(admin);
        var user = CreateClient();
        await LoginAsync(user, email);
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/v1/auth/me")).StatusCode);

        // Admin suspende → lockout + revogação de TODAS as sessões.
        var users = await DataAsync(await admin.GetAsync("/api/v1/users"));
        var target = users.EnumerateArray()
            .First(u => u.GetProperty("email").GetString() == email);
        Assert.Equal(HttpStatusCode.OK,
            (await admin.PostAsync($"/api/v1/users/{target.GetProperty("id").GetGuid()}/suspend", null)).StatusCode);

        // O cookie vivo morre na hora — o middleware vê a sessão revogada.
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/v1/auth/me")).StatusCode);
    }
}
