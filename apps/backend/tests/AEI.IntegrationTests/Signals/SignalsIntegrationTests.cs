using AEI.Application.Common;
using AEI.Application.Signals.Ports;
using AEI.Application.Signals.Queries;
using AEI.Domain.Signals;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Signals;

/// <summary>
/// Bounded context Signals — queries CQRS contra PostgreSQL real.
/// Semeia publicações, análises, métricas de atenção e corridas de
/// recolha no schema legado (PascalCase) e valida DTOs, ordenação,
/// filtros e honestidade do vazio.
/// </summary>
public sealed class SignalsIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AeiDbContext>(options =>
            options.UseNpgsql(_postgres.GetConnectionString()));
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<AeiDbContext>());
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
            typeof(AeiRoles).Assembly,
            typeof(AEI.Infrastructure.Services.DependencyInjection).Assembly));
        services.AddScoped<ISocialPlatformRepository, SocialPlatformRepository>();
        services.AddScoped<IAttentionMetricRepository, AttentionMetricRepository>();
        services.AddScoped<ISocialPublicationRepository, SocialPublicationRepository>();
        services.AddScoped<IPipelineStatusRepository, PipelineStatusRepository>();
        services.AddScoped<IMonitorTargetRepository, MonitorTargetRepository>();

        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        await db.Database.EnsureCreatedAsync();
        await SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private static async Task SeedAsync(AeiDbContext db)
    {
        var facebook = new SocialPlatform("facebook", "Facebook", "requires_credentials");
        var x = new SocialPlatform("x", "X", "requires_credentials");
        db.SocialPlatforms.AddRange(facebook, x);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        var pub1 = new SocialPublication(facebook.Id, "fb-1001", "post",
            collectedAt: now.AddHours(-2),
            textContent: "Debate sobre economia em Luanda",
            publishedAt: now.AddHours(-3),
            originalUrl: "https://facebook.com/p/1001",
            likes: 120, shares: 30, views: 5000, comments: 45,
            language: "pt", provinceGuess: "LUA", territoryConfidence: 0.7);
        var pub2 = new SocialPublication(x.Id, "x-2002", "post",
            collectedAt: now.AddHours(-1),
            textContent: "Sondagem ANIP mostra empate técnico",
            publishedAt: now.AddHours(-1),
            originalUrl: "https://x.com/p/2002",
            likes: 800, shares: 200, views: null, comments: 90,
            language: "pt");
        var pubOld = new SocialPublication(x.Id, "x-0999", "post",
            collectedAt: now.AddDays(-30),
            textContent: "Publicação antiga fora da janela",
            publishedAt: now.AddDays(-30),
            likes: 10);
        db.SocialPublications.AddRange(pub1, pub2, pubOld);
        await db.SaveChangesAsync();

        db.PublicationEntityLinks.AddRange(
            new PublicationEntityLink(pub1.Id, "topic", "economia", 0.9, "llm"),
            new PublicationEntityLink(pub2.Id, "topic", "sondagens", 0.8, "llm"),
            new PublicationEntityLink(pub2.Id, "party", "UNITA", 0.6, "regex"));

        db.ContentAnalyses.AddRange(
            new ContentAnalysis(pub1.Id, "sentiment", now.AddHours(-2),
                "{\"score\":0.4}", 0.85, "ollama-v1"),
            new ContentAnalysis(pub2.Id, "sentiment", now.AddHours(-1),
                "{\"score\":-0.2}", 0.7, "ollama-v1"));

        db.AttentionMetrics.AddRange(
            new AttentionMetric("national", now.AddDays(-6), now,
                publicationsCount: 10, totalEngagement: 5000,
                entityType: "topic", entityReference: "economia",
                sentimentScore: 0.3),
            new AttentionMetric("province", now.AddDays(-6), now,
                publicationsCount: 4, totalEngagement: 9000,
                provinceCode: "LUA", entityType: "topic",
                entityReference: "economia", sentimentScore: -0.1),
            new AttentionMetric("national", now.AddDays(-60), now.AddDays(-30),
                publicationsCount: 3, totalEngagement: 100)); // fora da janela de 7d

        db.CollectionRuns.AddRange(
            new CollectionRun(facebook.Id, "facebook_page", now.AddMinutes(-30),
                status: "ok", itemsCollected: 12, itemsRejected: 2,
                correlationId: "corr-1"),
            new CollectionRun(x.Id, "x_search", now.AddHours(-2),
                status: "requires_credentials", error: "401"));

        db.MonitorTargets.AddRange(
            new MonitorTarget(facebook.Id, "page", "page/angola24",
                displayName: "Angola 24", active: true),
            new MonitorTarget(x.Id, "keyword", "eleições 2027",
                displayName: "Eleicoes 2027", active: true),
            new MonitorTarget(x.Id, "profile", "user/inativo",
                active: false));

        await db.SaveChangesAsync();
    }

    private IMediator Mediator => _services.GetRequiredService<IMediator>();

    [Fact]
    public async Task GetSocialPlatforms_Returns_Ordered_By_Name()
    {
        var result = await Mediator.Send(new GetSocialPlatformsQuery());

        Assert.Equal(2, result.Count);
        Assert.Equal("facebook", result[0].Code);
        Assert.Equal("requires_credentials", result[0].ApiStatus);
        Assert.Equal("x", result[1].Code);
    }

    [Fact]
    public async Task GetAttentionMetrics_Orders_By_Engagement_Within_Window()
    {
        var result = await Mediator.Send(new GetAttentionMetricsQuery(Days: 7));

        // A métrica antiga (60d) fica fora da janela de 7 dias.
        Assert.Equal(2, result.Count);
        Assert.Equal(9000, result[0].TotalEngagement); // LUA primeiro
        Assert.Equal("LUA", result[0].ProvinceCode);
        Assert.Equal(-0.1, result[0].SentimentScore);
        Assert.Equal(5000, result[1].TotalEngagement);
    }

    [Fact]
    public async Task GetAttentionMetrics_Filters_By_Entity()
    {
        var result = await Mediator.Send(new GetAttentionMetricsQuery(
            Days: 30, EntityType: "topic", EntityReference: "sondagens"));

        Assert.Empty(result); // nenhuma métrica para "sondagens"
    }

    [Fact]
    public async Task GetSocialPublications_Returns_Recent_With_Links_And_Analyses()
    {
        var result = await Mediator.Send(new GetSocialPublicationsQuery(Take: 10));

        // Ordenado por PublishedAt desc: pub2 (x-2002) primeiro;
        // pubOld (30 dias) fica para o fim — publicações antigas não
        // são filtradas, só ordenadas.
        Assert.Equal(3, result.Count);
        Assert.Equal("X", result[0].PlatformName);
        Assert.Equal("x-0999", result[2].ExternalContentId);
        Assert.Empty(result[2].EntityLinks);
        Assert.Empty(result[2].Analyses);
        Assert.Equal("sondagens", result[0].EntityLinks.First(l => l.EntityType == "topic").EntityReference);
        Assert.Contains(result[0].Analyses, a => a.AnalysisType == "sentiment");
        Assert.Equal("ollama-v1", result[0].Analyses.First().ModelVersion);
    }

    [Fact]
    public async Task GetSocialPublications_Filters_By_EntityLink()
    {
        var result = await Mediator.Send(new GetSocialPublicationsQuery(
            EntityType: "party", EntityReference: "UNITA"));

        var pub = Assert.Single(result);
        Assert.Equal("x", pub.PlatformCode);
    }

    [Fact]
    public async Task GetSocialPublications_Unknown_Platform_Returns_Empty()
    {
        var result = await Mediator.Send(new GetSocialPublicationsQuery(PlatformId: 9999));

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetMonitorTargets_Filters_By_Platform_Kind_Active()
    {
        var all = await Mediator.Send(new GetMonitorTargetsQuery());

        Assert.Equal(3, all.Count);
        Assert.Equal("Facebook", all[0].PlatformName); // ordenado por plataforma
        Assert.Equal("page", all[0].Kind);

        var facebookOnly = await Mediator.Send(
            new GetMonitorTargetsQuery(PlatformId: 1));
        Assert.Single(facebookOnly);

        var keywords = await Mediator.Send(new GetMonitorTargetsQuery(Kind: "keyword"));
        var keyword = Assert.Single(keywords);
        Assert.Equal("X", keyword.PlatformName);
        Assert.Equal("eleições 2027", keyword.Reference);

        var activeOnly = await Mediator.Send(new GetMonitorTargetsQuery(Active: true));
        Assert.Equal(2, activeOnly.Count);
        Assert.All(activeOnly, t => Assert.True(t.Active));

        var empty = await Mediator.Send(new GetMonitorTargetsQuery(PlatformId: 9999));
        Assert.Empty(empty); // vazio honesto
    }

    [Fact]
    public async Task GetPipelineStatus_Returns_Counts_And_Recent_Runs()
    {
        var result = await Mediator.Send(new GetPipelineStatusQuery());

        Assert.Equal(3, result.Publications);
        Assert.Equal(2, result.Analyses);
        Assert.Equal(3, result.EntityLinks);
        Assert.Equal(2, result.RecentRuns.Count);
        // Mais recente primeiro
        Assert.Equal("facebook_page", result.RecentRuns[0].CollectorName);
        Assert.Equal("ok", result.RecentRuns[0].Status);
        Assert.Equal("Facebook", result.RecentRuns[0].PlatformName);
        Assert.Equal("requires_credentials", result.RecentRuns[1].Status);
    }
}
