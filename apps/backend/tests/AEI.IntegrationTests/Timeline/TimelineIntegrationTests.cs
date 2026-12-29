using AEI.Application.Common;
using AEI.Application.Timeline.Ports;
using AEI.Application.Timeline.Queries;
using AEI.Domain.Electoral;
using AEI.Domain.Knowledge;
using AEI.Domain.People;
using AEI.Domain.Timeline;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Timeline;

/// <summary>
/// Bounded context Timeline — queries CQRS de ciclos/rondas/marcos
/// eleitorais, eventos políticos, declarações e propostas contra
/// PostgreSQL real. Valida proveniência, ligações de entidade e o
/// vazio honesto.
/// </summary>
public sealed class TimelineIntegrationTests : IAsyncLifetime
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
        services.AddScoped<IElectionCalendarRepository, ElectionCalendarRepository>();
        services.AddScoped<IPoliticalEventRepository, PoliticalEventRepository>();
        services.AddScoped<IPublicStatementRepository, PublicStatementRepository>();
        services.AddScoped<IProposalRepository, ProposalRepository>();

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
        var election = new Election(2032, "presidencial",
            Utc(2032, 8, 24), null, "CNE");
        var party = new PoliticalParty("MPLA", "Movimento Popular");
        var source = new DataSource("Jornal Teste", "news");
        db.Elections.Add(election);
        db.PoliticalParties.Add(party);
        db.DataSources.Add(source);
        await db.SaveChangesAsync();

        var person = new Person("Ana Teste", "ana-teste");
        db.People.Add(person);
        var ballot = new Candidacy("Ana Teste", "Ana T.",
            partyId: party.Id, electionId: election.Id);
        db.Candidacies.Add(ballot);
        await db.SaveChangesAsync();

        db.ElectionCycles.Add(new ElectionCycle("Ciclo 2032", 2032, 2033));
        db.ElectionRounds.AddRange(
            new ElectionRound(election.Id, 1, Utc(2032, 8, 24), "CNE"),
            new ElectionRound(election.Id, 2, Utc(2032, 10, 14)));
        db.ElectionTimelineEntries.AddRange(
            new ElectionTimelineEntry(election.Id, Utc(2032, 1, 10),
                "Convocatória emitida", sourceReference: "decreto.presidencial"),
            new ElectionTimelineEntry(election.Id, Utc(2032, 8, 24),
                "1ª volta — dia de voto"));

        var debate = new PoliticalEvent(Utc(2032, 7, 1),
            "Debate presidencial", "Debate na RTP",
            territoryCode: "LUA", sourceReference: "rtp.ao/debate");
        db.PoliticalEvents.Add(debate);
        await db.SaveChangesAsync();
        db.EventEntityLinks.Add(new EventEntityLink(debate.Id,
            "Person", "ana-teste", "speaker"));

        db.PublicStatements.Add(new PublicStatement(
            "Comprometo-me com a educação", Utc(2032, 7, 2),
            personId: person.Id, candidateId: ballot.Id, sourceId: source.Id,
            sourceReference: "entrevista.full"));

        var claim = new SourceClaim(source.Id,
            "Programa prevê 100 novas escolas", Utc(2032, 5, 1),
            entityType: "Proposal", entityReference: "educacao",
            verificationStatus: "verified");
        db.SourceClaims.Add(claim);
        await db.SaveChangesAsync();

        var proposal = new Proposal("Programa Electoral 2032",
            candidateId: ballot.Id, partyId: party.Id, electionId: election.Id,
            content: "Ver propostas detalhadas", sourceReference: "programa.pdf");
        db.Proposals.Add(proposal);
        await db.SaveChangesAsync();
        db.ProposalClaims.Add(new ProposalClaim(proposal.Id, claim.Id));

        await db.SaveChangesAsync();
    }

    private ISender Sender => _services.GetRequiredService<ISender>();

    [Fact]
    public async Task Cycles_And_Rounds_And_Timeline()
    {
        var cycles = await Sender.Send(new GetElectionCyclesQuery());
        var cycle = Assert.Single(cycles);
        Assert.Equal("Ciclo 2032", cycle.Name);
        Assert.Equal(2032, cycle.StartYear);

        var rounds = await Sender.Send(new GetElectionRoundsQuery());
        Assert.Equal(2, rounds.Count);
        Assert.Equal(2032, rounds[0].ElectionYear);
        Assert.Equal(1, rounds[0].Number);

        var timeline = await Sender.Send(new GetElectionTimelineQuery());
        Assert.Equal(2, timeline.Count);
        Assert.Equal("1ª volta — dia de voto", timeline[0].Title); // mais recente
        Assert.Equal("decreto.presidencial", timeline[1].SourceReference);
    }

    [Fact]
    public async Task Events_WithEntityLinks_AndFilters()
    {
        var all = await Sender.Send(new GetPoliticalEventsQuery());
        var debate = Assert.Single(all);
        Assert.Equal("Debate presidencial", debate.Title);
        Assert.Equal("LUA", debate.TerritoryCode);
        var link = Assert.Single(debate.EntityLinks);
        Assert.Equal("Person", link.EntityType);
        Assert.Equal("ana-teste", link.EntityReference);
        Assert.Equal("speaker", link.Role);

        var byEntity = await Sender.Send(new GetPoliticalEventsQuery(
            EntityType: "Person", EntityReference: "ana-teste"));
        Assert.Single(byEntity);

        var byTerritory = await Sender.Send(
            new GetPoliticalEventsQuery(TerritoryCode: "BGO"));
        Assert.Empty(byTerritory); // vazio honesto
    }

    [Fact]
    public async Task Statements_WithPersonAndSource_Resolved()
    {
        var statements = await Sender.Send(new GetPublicStatementsQuery());
        var single = Assert.Single(statements);
        Assert.Equal("Ana Teste", single.PersonName);
        Assert.Equal("ana-teste", single.PersonSlug);
        Assert.Equal("Ana T.", single.CandidacyName);
        Assert.Equal("Jornal Teste", single.SourceName);
        Assert.Equal("entrevista.full", single.SourceReference);

        var byPerson = await Sender.Send(new GetPublicStatementsQuery(PersonId: 9999));
        Assert.Empty(byPerson);
    }

    [Fact]
    public async Task Proposals_WithClaimsAndProvenance()
    {
        var proposals = await Sender.Send(new GetProposalsQuery());
        var proposal = Assert.Single(proposals);
        Assert.Equal("Programa Electoral 2032", proposal.Title);
        Assert.Equal("MPLA", proposal.PartyAcronym);
        Assert.Equal(2032, proposal.ElectionYear);
        Assert.Equal("Ana T.", proposal.CandidacyName);

        var claim = Assert.Single(proposal.Claims);
        Assert.Equal("Programa prevê 100 novas escolas", claim.Claim);
        Assert.Equal("Jornal Teste", claim.SourceName);
        Assert.Equal("verified", claim.VerificationStatus);

        var none = await Sender.Send(new GetProposalsQuery(PartyId: 9999));
        Assert.Empty(none); // vazio honesto
    }
}
