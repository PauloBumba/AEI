using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AEI.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AEI.IntegrationTests.Identity;

/// <summary>
/// Gestão de contas admin — convites multi-role com ciclo de vida
/// completo (emitir/roles/reenviar/cancelar), listagem de
/// utilizadores e suspensão (SECURITY_ARCHITECTURE §2,
/// ADMIN_PANEL_SPEC `/admin/utilizadores`). Tudo exige role Admin.
/// </summary>
[Collection("AeiApi")]
public sealed class AdminUserManagementTests(AeiWebApplicationFactory factory)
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

    /// <summary>Fluxo completo do convite → conta activa; devolve o id do utilizador.</summary>
    private async Task<Guid> ProvisionUserAsync(
        HttpClient admin, string email, params string[] roles)
    {
        var (inviteId, token) = await CreateInviteAsync(admin, email, roles);

        var accept = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        var activate = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/activate", new
        {
            token,
            password = "Senha@123",
            displayName = "Utilizador"
        });
        Assert.Equal(HttpStatusCode.OK, activate.StatusCode);

        var users = await admin.GetAsync("/api/v1/users");
        var data = await DataAsync(users);
        return data.EnumerateArray()
            .First(user => user.GetProperty("email").GetString() == email)
            .GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Invite_List_Shows_Lifecycle_States()
    {
        var admin = await LoginAdminAsync();
        var email = $"life-{Guid.NewGuid():N}@aei.test";

        var (inviteId, token) = await CreateInviteAsync(admin, email, "Viewer", "Operator");

        // Multi-role fica gravado no convite.
        var invites = await DataAsync(await admin.GetAsync("/api/v1/users/invites"));
        var entry = invites.EnumerateArray()
            .First(i => i.GetProperty("id").GetGuid() == inviteId);
        Assert.Equal("pending", entry.GetProperty("status").GetString());
        var roles = entry.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ToArray();
        Assert.Contains("Viewer", roles);
        Assert.Contains("Operator", roles);

        // Ciclo: accept → activated.
        await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token });
        await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/activate", new
        {
            token,
            password = "Senha@123"
        });

        invites = await DataAsync(await admin.GetAsync("/api/v1/users/invites"));
        entry = invites.EnumerateArray()
            .First(i => i.GetProperty("id").GetGuid() == inviteId);
        Assert.Equal("activated", entry.GetProperty("status").GetString());
    }

    [Fact]
    public async Task SetRoles_And_RotateToken_On_Pending_Invite()
    {
        var admin = await LoginAdminAsync();
        var email = $"rot-{Guid.NewGuid():N}@aei.test";
        var (inviteId, oldToken) = await CreateInviteAsync(admin, email, "Viewer");

        // SetRoles: Viewer → Operator.
        var setRoles = await admin.PutAsJsonAsync($"/api/v1/users/invites/{inviteId}/roles", new
        {
            roles = new[] { "Operator" }
        });
        Assert.Equal(HttpStatusCode.OK, setRoles.StatusCode);

        // RotateToken: novo token; o antigo morre.
        var rotate = await admin.PostAsync($"/api/v1/users/invites/{inviteId}/rotate-token", null);
        Assert.Equal(HttpStatusCode.OK, rotate.StatusCode);
        var rotateData = await DataAsync(rotate);
        var newToken = rotateData.GetProperty("token").GetString()!;
        Assert.NotEqual(oldToken, newToken);

        var oldAccept = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token = oldToken });
        Assert.Equal(HttpStatusCode.Unauthorized, oldAccept.StatusCode);

        var newAccept = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token = newToken });
        Assert.Equal(HttpStatusCode.OK, newAccept.StatusCode);

        // Role actualizada aplica-se na activação → Operator.
        await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/activate", new
        {
            token = newToken,
            password = "Senha@123"
        });
        var userClient = CreateClient();
        var login = await userClient.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Senha@123"
        });
        var loginData = await DataAsync(login);
        Assert.Contains("Operator", loginData.GetProperty("user")
            .GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
    }

    [Fact]
    public async Task Cancelled_Invite_Cannot_Be_Accepted()
    {
        var admin = await LoginAdminAsync();
        var email = $"cancel-{Guid.NewGuid():N}@aei.test";
        var (inviteId, token) = await CreateInviteAsync(admin, email);

        var cancel = await admin.PostAsync($"/api/v1/users/invites/{inviteId}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);

        var accept = await admin.PostAsJsonAsync($"/api/v1/invites/{inviteId}/accept", new { token });
        Assert.Equal(HttpStatusCode.Conflict, accept.StatusCode);

        // SetRoles/Rotate também falham fora de pending.
        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.PutAsJsonAsync($"/api/v1/users/invites/{inviteId}/roles",
                new { roles = new[] { "Viewer" } })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.PostAsync($"/api/v1/users/invites/{inviteId}/rotate-token", null)).StatusCode);
    }

    [Fact]
    public async Task Suspend_Then_Reactivate_User()
    {
        var admin = await LoginAdminAsync();
        var email = $"sus-{Guid.NewGuid():N}@aei.test";
        var userId = await ProvisionUserAsync(admin, email);

        var suspend = await admin.PostAsync($"/api/v1/users/{userId}/suspend", null);
        Assert.Equal(HttpStatusCode.OK, suspend.StatusCode);

        var userClient = CreateClient();
        var blockedLogin = await userClient.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, blockedLogin.StatusCode);

        var reactivate = await admin.PostAsync($"/api/v1/users/{userId}/reactivate", null);
        Assert.Equal(HttpStatusCode.OK, reactivate.StatusCode);

        var login = await userClient.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Suspend_Self_And_Unknown_User_Fail()
    {
        var admin = await LoginAdminAsync();

        var users = await DataAsync(await admin.GetAsync("/api/v1/users"));
        var self = users.EnumerateArray()
            .First(u => u.GetProperty("email").GetString() == "admin@aei.test");
        var selfSuspend = await admin.PostAsync($"/api/v1/users/{self.GetProperty("id").GetGuid()}/suspend", null);
        Assert.Equal(HttpStatusCode.Conflict, selfSuspend.StatusCode);

        var unknown = await admin.PostAsync($"/api/v1/users/{Guid.NewGuid()}/suspend", null);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task Users_Endpoints_Require_Admin()
    {
        var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("/api/v1/users/invites", new
            {
                email = "x@aei.test",
                roles = new[] { "Viewer" }
            })).StatusCode);

        var admin = await LoginAdminAsync();
        var viewerEmail = $"view-{Guid.NewGuid():N}@aei.test";
        await ProvisionUserAsync(admin, viewerEmail, "Viewer");

        var viewer = CreateClient();
        var viewerLogin = await viewer.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = viewerEmail,
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.OK, viewerLogin.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await viewer.GetAsync("/api/v1/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await viewer.GetAsync("/api/v1/users/invites")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await viewer.PostAsJsonAsync("/api/v1/users/invites", new
            {
                email = "y@aei.test",
                roles = new[] { "Viewer" }
            })).StatusCode);
    }

    [Fact]
    public async Task CreateInvite_Validation_Errors()
    {
        var admin = await LoginAdminAsync();

        // E-mail inválido → 400.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/v1/users/invites", new
            {
                email = "not-an-email",
                roles = new[] { "Viewer" }
            })).StatusCode);

        // Role inválida → 400.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/v1/users/invites", new
            {
                email = $"badrole-{Guid.NewGuid():N}@aei.test",
                roles = new[] { "SuperAdmin" }
            })).StatusCode);

        // Sem roles → 400.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/v1/users/invites", new
            {
                email = $"norole-{Guid.NewGuid():N}@aei.test",
                roles = Array.Empty<string>()
            })).StatusCode);

        // Convite pendente duplicado → 409.
        var email = $"dup-{Guid.NewGuid():N}@aei.test";
        Assert.Equal(HttpStatusCode.OK,
            (await admin.PostAsJsonAsync("/api/v1/users/invites", new
            {
                email,
                roles = new[] { "Viewer" }
            })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.PostAsJsonAsync("/api/v1/users/invites", new
            {
                email,
                roles = new[] { "Viewer" }
            })).StatusCode);
    }
}
