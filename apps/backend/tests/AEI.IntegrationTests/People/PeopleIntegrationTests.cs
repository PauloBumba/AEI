using AEI.Application.Common;
using AEI.Application.People.Ports;
using AEI.Application.People.Queries;
using AEI.Domain.Electoral;
using AEI.Domain.People;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.People;

/// <summary>
/// Bounded context People — queries CQRS do núcleo identitário
/// (DOMAIN_MODEL.md §2) contra PostgreSQL real. Semeia pessoas com
/// secções, posições, mandatos, vínculos, candidaturas formais,
/// história partidária e coligações; valida o agregado completo,
/// pesquisa por nome e o vazio honesto.
/// </summary>
public sealed class PeopleIntegrationTests : IAsyncLifetime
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
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IPartyHistoryRepository, PartyHistoryRepository>();
        services.AddScoped<ICoalitionRepository, CoalitionRepository>();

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

    private static DateTime Utc(int y, int m, int d) =>
        new(y, m, d, 0, 0, 0, DateTimeKind.Utc);

    private static async Task SeedAsync(AeiDbContext db)
    {
        var election = new Election(2030, "presidencial",
            Utc(2030, 8, 24), null, "CNE");
        var party = new PoliticalParty("MPLA", "Movimento Popular");
        var other = new PoliticalParty("UNITA", "União para a Mudança");
        db.Elections.Add(election);
        db.PoliticalParties.AddRange(party, other);
        await db.SaveChangesAsync();

        var person = new Person("João Baptista", "joao-baptista",
            Utc(1960, 3, 15), "Figura pública angolana");
        db.People.Add(person);
        await db.SaveChangesAsync();

        db.BiographySections.Add(new BiographySection(person.Id, "carreira",
            "Dirigente desde 1990", sourceReference: "biografia.oficial"));
        db.PoliticalPositions.Add(new PoliticalPosition(person.Id,
            "saúde universal", Utc(2025, 1, 10),
            "Defendo saúde universal", sourceReference: "debate.candidato"));
        db.Mandates.Add(new Mandate(person.Id, "governador",
            Utc(2012, 9, 1), Utc(2020, 9, 1), "LUA", electionId: null));
        db.PartyMemberships.Add(new PartyMembership(person.Id, party.Id,
            Utc(1990, 1, 1), role: "militante"));
        db.ElectionCandidacies.Add(new ElectionCandidacy(person.Id, election.Id,
            status: "approved", partyId: party.Id));

        db.PartyHistories.AddRange(
            new PartyHistory(party.Id, "founded", "Fundação do MPLA",
                Utc(1956, 12, 10), sourceReference: "historia.partido"),
            new PartyHistory(party.Id, "rename", "Mudança de designação",
                Utc(1977, 9, 11)));

        var coalition = new Coalition("Aliança Multipartidária", election.Id);
        db.Coalitions.Add(coalition);
        await db.SaveChangesAsync();
        db.CoalitionMembers.AddRange(
            new CoalitionMember(coalition.Id, party.Id),
            new CoalitionMember(coalition.Id, other.Id));

        await db.SaveChangesAsync();
    }

    private ISender Sender => _services.GetRequiredService<ISender>();

    [Fact]
    public async Task People_Search_ByTerm_And_EmptyHonest()
    {
        var found = await Sender.Send(new GetPeopleQuery(Term: "baptista"));
        var single = Assert.Single(found);
        Assert.Equal("João Baptista", single.FullName);
        Assert.Equal("joao-baptista", single.Slug);

        var all = await Sender.Send(new GetPeopleQuery());
        Assert.Single(all);

        var none = await Sender.Send(new GetPeopleQuery(Term: "inexistente"));
        Assert.Empty(none); // vazio honesto
    }

    [Fact]
    public async Task Person_BySlug_ReturnsFullAggregate()
    {
        var p = await Sender.Send(new GetPersonQuery(Slug: "joao-baptista"));

        Assert.NotNull(p);
        Assert.Equal("Figura pública angolana", p.Biography);

        var section = Assert.Single(p.BiographySections);
        Assert.Equal("carreira", section.Section);
        Assert.Equal("biografia.oficial", section.SourceReference);

        var position = Assert.Single(p.Positions);
        Assert.Equal("saúde universal", position.Position);
        Assert.Equal(Utc(2025, 1, 10), position.DeclaredAt);

        var mandate = Assert.Single(p.Mandates);
        Assert.Equal("governador", mandate.Office);
        Assert.Equal("LUA", mandate.TerritoryCode);

        var membership = Assert.Single(p.Memberships);
        Assert.Equal("MPLA", membership.PartyAcronym);
        Assert.Equal("militante", membership.Role);

        var candidacy = Assert.Single(p.Candidacies);
        Assert.Equal("approved", candidacy.Status);
        Assert.Equal("MPLA", candidacy.PartyAcronym);
        Assert.Equal(2030, candidacy.ElectionYear);
    }

    [Fact]
    public async Task Person_ById_And_NotFound()
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var id = await db.People.Select(x => x.Id).SingleAsync();

        var byId = await Sender.Send(new GetPersonQuery(Id: id));
        Assert.NotNull(byId);
        Assert.Equal(id, byId.Id);

        Assert.Null(await Sender.Send(new GetPersonQuery(Id: 9999)));
        Assert.Null(await Sender.Send(new GetPersonQuery(Slug: "fantasma")));
    }

    [Fact]
    public async Task PartyHistory_OrderedByDateDesc_WithSource()
    {
        var history = await Sender.Send(new GetPartyHistoryQuery(PartyId: 1));

        Assert.Equal(2, history.Count);
        Assert.Equal("rename", history[0].EventType); // 1977 > 1956
        Assert.Equal("historia.partido", history[1].SourceReference);
    }

    [Fact]
    public async Task Coalitions_WithMembers_AndElectionFilter()
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var electionId = await db.Elections
            .Where(e => e.Year == 2030).Select(e => e.Id).SingleAsync();

        var all = await Sender.Send(new GetCoalitionsQuery());
        var coalition = Assert.Single(all);
        Assert.Equal("Aliança Multipartidária", coalition.Name);
        Assert.Equal(2030, coalition.ElectionYear);
        Assert.Equal(2, coalition.Members.Count);
        Assert.Equal("MPLA", coalition.Members[0].PartyAcronym); // ordenado por sigla

        var byElection = await Sender.Send(new GetCoalitionsQuery(ElectionId: electionId));
        Assert.Single(byElection);

        var none = await Sender.Send(new GetCoalitionsQuery(ElectionId: 9999));
        Assert.Empty(none); // vazio honesto
    }
}
