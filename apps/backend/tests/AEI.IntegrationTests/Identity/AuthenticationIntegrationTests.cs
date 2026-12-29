using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AEI.IntegrationTests.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AEI.IntegrationTests.Identity;

/// <summary>
/// Slice Identity — register/login/logout/me sobre PostgreSQL real.
/// Cobre: criação de utilizador com role Viewer, cookie de sessão,
/// anti-enumeração (senha errada = mesma resposta de e-mail inexistente),
/// bootstrap do admin via configuração.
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

    [Fact]
    public async Task Register_Then_Login_Then_Me_Returns_User_With_Cookie()
    {
        var client = CreateClient();
        var email = $"user-{Guid.NewGuid():N}@aei.test";

        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            displayName = "Utilizador Teste",
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var envelope = await ReadEnvelopeAsync(login);
        Assert.True(envelope.RootElement.GetProperty("isSuccess").GetBoolean());
        var data = envelope.RootElement.GetProperty("data");
        Assert.Equal(email, data.GetProperty("user").GetProperty("email").GetString());
        Assert.Contains("Viewer", data.GetProperty("user").GetProperty("roles").EnumerateArray()
            .Select(role => role.GetString()));

        var me = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        using var meEnvelope = await ReadEnvelopeAsync(me);
        var meData = meEnvelope.RootElement.GetProperty("data");
        Assert.Equal(email, meData.GetProperty("email").GetString());
        Assert.Equal("Utilizador Teste", meData.GetProperty("displayName").GetString());
        Assert.Contains("Viewer", meData.GetProperty("roles").EnumerateArray()
            .Select(role => role.GetString()));
    }

    [Fact]
    public async Task Login_With_Wrong_Password_Returns_401()
    {
        var client = CreateClient();
        var email = $"wrong-{Guid.NewGuid():N}@aei.test";

        await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            displayName = "Utilizador",
            password = "Senha@123"
        });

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
    public async Task Register_Duplicate_Email_Returns_409()
    {
        var client = CreateClient();
        var email = $"dup-{Guid.NewGuid():N}@aei.test";

        var first = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            displayName = "Primeiro",
            password = "Senha@123"
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            displayName = "Segundo",
            password = "Outra@123"
        });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Logout_Revokes_Cookie()
    {
        var client = CreateClient();
        var email = $"logout-{Guid.NewGuid():N}@aei.test";

        await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            displayName = "Logout",
            password = "Senha@123"
        });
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

        using var envelope = await ReadEnvelopeAsync(login);
        var roles = envelope.RootElement.GetProperty("data")
            .GetProperty("user").GetProperty("roles").EnumerateArray()
            .Select(role => role.GetString());
        Assert.Contains("Admin", roles);
    }
}
