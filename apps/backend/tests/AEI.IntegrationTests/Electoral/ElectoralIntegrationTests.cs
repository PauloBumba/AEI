using AEI.Application.Common;
using AEI.Application.Electoral.Ports;
using AEI.Application.Electoral.Queries;
using AEI.Domain.Electoral;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Electoral;

/// <summary>
/// Bounded context Electoral — queries CQRS contra PostgreSQL real.
/// Semeia dados no schema legado (PascalCase) e valida DTOs, ordenação,
/// filtros e honestidade do vazio.
/// </summary>
public sealed class ElectoralIntegrationTests : IAsyncLifetime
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
        services.AddScoped<IProvinceRepository, ProvinceRepository>();
        services.AddScoped<IElectionRepository, ElectionRepository>();
        services.AddScoped<IElectoralResultRepository, ElectoralResultRepository>();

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
        var luanda = new Province("LUA", "Luanda", "Luanda", 8_000_000);
        var benguela = new Province("BGO", "Benguela", "Benguela", 2_500_000);
        db.Provinces.AddRange(luanda, benguela);

        var election2022 = new Election(2022, "presidencial",
            new DateTime(2022, 8, 24, 0, 0, 0, DateTimeKind.Utc), null, "CNE");
        db.Elections.Add(election2022);

        var mplA = new PoliticalParty("MPLA", "Movimento Popular de Libertação de Angola");
        var unita = new PoliticalParty("UNITA", "União Nacional para a Independência Total de Angola");
        db.PoliticalParties.AddRange(mplA, unita);
        await db.SaveChangesAsync(); // ids reais para as FKs

        var candidateLourenco = new Candidacy("João Lourenço", "João Lourenço",
            partyId: mplA.Id, electionId: election2022.Id);
        db.Candidacies.Add(candidateLourenco);
        await db.SaveChangesAsync();

        db.ElectoralResults.AddRange(
            new ElectoralResult(election2022.Id, candidateLourenco.Id, provinceId: null,
                round: 1, votes: 4_500_000, percentage: 51.2m, sourceReference: "CNE 2022"),
            new ElectoralResult(election2022.Id, candidateLourenco.Id, luanda.Id,
                round: 1, votes: 2_000_000, percentage: 60.1m, sourceReference: "CNE 2022"),
            new ElectoralResult(election2022.Id, candidateLourenco.Id, benguela.Id,
                round: 1, votes: 900_000, percentage: 55.0m, sourceReference: "CNE 2022"));

        await db.SaveChangesAsync();
    }

    private IMediator Mediator => _services.GetRequiredService<IMediator>();

    [Fact]
    public async Task GetProvinces_Returns_Ordered_By_Name()
    {
        var result = await Mediator.Send(new GetProvincesQuery());

        Assert.Equal(2, result.Count);
        Assert.Equal("Benguela", result[0].Name);
        Assert.Equal("Luanda", result[1].Name);
        Assert.Equal("LUA", result[1].Code);
        Assert.Equal(8_000_000, result[1].Population);
    }

    [Fact]
    public async Task GetElections_Returns_Ordered_By_Year_Desc()
    {
        var result = await Mediator.Send(new GetElectionsQuery());

        var election = Assert.Single(result);
        Assert.Equal(2022, election.Year);
        Assert.Equal("presidencial", election.Type);
        Assert.Equal("CNE", election.OfficialSource);
    }

    [Fact]
    public async Task GetElectionResults_Returns_Rows_Ordered_By_Percentage()
    {
        var result = await Mediator.Send(new GetElectionResultsQuery());

        Assert.Equal(3, result.Count);
        // Ordenado por Percentage desc: Benguela 55.0? não — 60.1 Luanda primeiro
        Assert.Equal(60.1m, result[0].Percentage);
        Assert.Equal("Luanda", result[0].ProvinceName);
        Assert.Equal("João Lourenço", result[0].CandidacyName);
        Assert.Null(result[2].ProvinceName); // linha nacional
    }

    [Fact]
    public async Task GetElectionResults_Filtered_By_Province()
    {
        var provinces = await Mediator.Send(new GetProvincesQuery());
        var luanda = provinces.Single(p => p.Code == "LUA");

        var result = await Mediator.Send(new GetElectionResultsQuery(ProvinceId: luanda.Id));

        var row = Assert.Single(result);
        Assert.Equal("Luanda", row.ProvinceName);
        Assert.Equal(2_000_000, row.Votes);
    }

    [Fact]
    public async Task GetElectionResults_Unknown_Election_Returns_Empty()
    {
        var result = await Mediator.Send(new GetElectionResultsQuery(ElectionId: 9999));
        Assert.Empty(result);
    }
}
