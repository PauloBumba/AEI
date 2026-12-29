using AEI.Api;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Common;

/// <summary>
/// Fixture partilhada por TODOS os testes que usam a API completa —
/// um único contentor Postgres e um único host. Sem isto, factories
/// paralelas corriam com env vars globais (connection string) e
/// colidiam na mesma base.
/// </summary>
[CollectionDefinition("AeiApi")]
public class AeiApiCollection : ICollectionFixture<AeiWebApplicationFactory>;

/// <summary>
/// Factory de integração: PostgreSQL real via Testcontainers (imagem já
/// presente localmente — sem pull do Docker Hub) + pipeline completo da API
/// (cookie auth, controllers, envelope ApiResponse). A connection string é
/// injectada por variáveis de ambiente depois do contentor arrancar.
/// Usar sempre via [Collection("AeiApi")] — nunca IClassFixture directo.
/// </summary>
public class AeiWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Imagem já presente localmente — evita pull do Docker Hub.
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Handlers de teste (pipeline behaviors) + sonda partilhada.
            services.AddSingleton<PipelineProbe>();
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(
                typeof(PipelineBehaviorsIntegrationTests).Assembly));
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", _postgres.GetConnectionString());
        Environment.SetEnvironmentVariable("AEI__Admin__Email", "admin@aei.test");
        Environment.SetEnvironmentVariable("AEI__Admin__Password", "Admin@123");
        Environment.SetEnvironmentVariable("AEI__Admin__DisplayName", "Administrador AEI");
        // Limites de rate limiting altos — a suite faz centenas de pedidos
        // por minuto; os testes dedicados usam factory própria com limites baixos.
        Environment.SetEnvironmentVariable("RateLimiting__AuthPermitsPerMinute", "100000");
        Environment.SetEnvironmentVariable("RateLimiting__PublicPermitsPerMinute", "100000");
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
