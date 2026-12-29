using System.Net;
using System.Net.Http.Json;
using AEI.Api;
using AEI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Identity;

/// <summary>
/// Factory dedicada com limites de rate limiting mínimos — o host da
/// suite partilhada corre com limites altos (fábrica de testes faz
/// centenas de pedidos). Contentor Postgres próprio: os limites são
/// por host, não partilhados.
/// </summary>
public sealed class RateLimitedWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["AEI:Admin:Email"] = "admin@aei.test",
                ["AEI:Admin:Password"] = "Admin@123",
                ["AEI:Admin:DisplayName"] = "Administrador AEI",
                ["RateLimiting:AuthPermitsPerMinute"] = "3",
                ["RateLimiting:PublicPermitsPerMinute"] = "4"
            }));

        builder.ConfigureServices(services =>
        {
            // A connection string do env (fixture partilhada) pode ganhar à
            // config in-memory — substituímos o registo do DbContext pela
            // do contentor próprio, deterministicamente.
            var connectionString = _postgres.GetConnectionString();
            foreach (var descriptor in services
                         .Where(d => d.ServiceType == typeof(DbContextOptions<AeiDbContext>))
                         .ToList())
                services.Remove(descriptor);
            services.AddDbContext<AeiDbContext>(options => options.UseNpgsql(connectionString));
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // AddInfrastructure lê a connection string via env no entry point
        // do Program — tem de estar definida antes do primeiro CreateClient.
        // A suite corre sem paralelização (ver AssemblyInfo): a fixture
        // partilhada ou esta é dona da env var de cada vez, nunca ambas.
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection", _postgres.GetConnectionString());
        Environment.SetEnvironmentVariable("AEI__Admin__Email", "admin@aei.test");
        Environment.SetEnvironmentVariable("AEI__Admin__Password", "Admin@123");
        Environment.SetEnvironmentVariable("AEI__Admin__DisplayName", "Administrador AEI");
        Environment.SetEnvironmentVariable("RateLimiting__AuthPermitsPerMinute", "3");
        Environment.SetEnvironmentVariable("RateLimiting__PublicPermitsPerMinute", "4");
    }

    public new async Task DisposeAsync()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", null);
        Environment.SetEnvironmentVariable("AEI__Admin__Email", null);
        Environment.SetEnvironmentVariable("AEI__Admin__Password", null);
        Environment.SetEnvironmentVariable("AEI__Admin__DisplayName", null);
        Environment.SetEnvironmentVariable("RateLimiting__AuthPermitsPerMinute", null);
        Environment.SetEnvironmentVariable("RateLimiting__PublicPermitsPerMinute", null);
        await _postgres.DisposeAsync();
    }
}

/// <summary>
/// Rate limiting (SECURITY_ARCHITECTURE §4): "auth" nos endpoints de
/// login/registo, "public" nas APIs de leitura. Estouro → 429.
/// </summary>
public sealed class RateLimitIntegrationTests : IClassFixture<RateLimitedWebApplicationFactory>
{
    private readonly RateLimitedWebApplicationFactory _factory;

    public RateLimitIntegrationTests(RateLimitedWebApplicationFactory factory)
        => _factory = factory;

    // Os limites são janelas fixas de 1 minuto partilhadas por toda a
    // factory — os cenários correm num único teste para não se
    // esgotarem os permits uns aos outros por ordem de execução.
    [Fact]
    public async Task Rate_Limits_Are_Enforced_Per_Policy()
    {
        var client = _factory.CreateClient();

        // "auth": 3 pedidos permitidos (credenciais erradas → 401, contam).
        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
            {
                email = $"brute-{Guid.NewGuid():N}@aei.test",
                password = "Errada@123"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var limitedAuth = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "outro@aei.test",
            password = "Errada@123"
        });
        Assert.Equal(HttpStatusCode.TooManyRequests, limitedAuth.StatusCode);

        // "public": 4 leituras permitidas, a 5.ª → 429 — e a política
        // "auth" esgotada não afecta as leituras (partições por política).
        for (var i = 0; i < 4; i++)
        {
            var response = await client.GetAsync("/api/v1/electoral/provinces");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var limitedPublic = await client.GetAsync("/api/v1/electoral/provinces");
        Assert.Equal(HttpStatusCode.TooManyRequests, limitedPublic.StatusCode);
    }
}
