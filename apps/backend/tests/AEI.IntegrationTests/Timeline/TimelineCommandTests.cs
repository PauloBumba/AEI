using System.Security.Claims;
using AEI.Application.People.Commands;
using AEI.Application.Timeline.Commands;
using AEI.Domain.Electoral;
using AEI.Domain.Knowledge;
using AEI.Domain.People;
using AEI.Domain.Territorial;
using AEI.Domain.Timeline;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Timeline;

/// <summary>
/// Write-side da linha do tempo (DOMAIN_MODEL.md §3/§4) — ciclos,
/// rondas, marcos oficiais, acontecimentos com ligações a entidades,
/// declarações e propostas com proveniência via SourceClaim.
/// Admin|Operator, auditado, cache "timeline" invalidado.
/// </summary>
[Collection("AeiApi")]
public class TimelineCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "timeline@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    private static string Suffix() => Guid.NewGuid().ToString("N")[..8];

    /// <summary>Semear dados de referência directamente (Election/Party/Candidacy/DataSource/SourceClaim/Person/GeoUnit).</summary>
    private async Task<Seed> SeedAsync()
    {
        using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var suffix = Suffix();

        var election = new Election(2100 + Random.Shared.Next(0, 90), "presidencial",
            new DateTime(2101, 8, 24, 0, 0, 0, DateTimeKind.Utc), null, "CNE");
        var party = new PoliticalParty($"T{suffix}", $"Partido {suffix}");
        var unit = new GeographicUnit($"TL-{suffix}", $"Território {suffix}", "province");
        var source = new DataSource($"Fonte {suffix}", "official", $"https://example.test/{suffix}");
        db.Elections.Add(election);
        db.PoliticalParties.Add(party);
        db.GeographicUnits.Add(unit);
        db.DataSources.Add(source);
        await db.SaveChangesAsync();

        var candidacy = new Candidacy($"Candidato {suffix}", electionId: election.Id, partyId: party.Id);
        var claim = new SourceClaim(source.Id, $"Afirmação {suffix}",
            DateTime.UtcNow, "person", $"person-{suffix}", unit.Code, "Jornal X");
        var person = new Person($"Pessoa {suffix}", $"tl-{suffix}");
        db.Candidacies.Add(candidacy);
        db.SourceClaims.Add(claim);
        db.People.Add(person);
        await db.SaveChangesAsync();

        return new Seed(election.Id, party.Id, unit.Code, source.Id, candidacy.Id, claim.Id, person.Id);
    }

    private sealed record Seed(
        int ElectionId, int PartyId, string TerritoryCode, int SourceId,
        int CandidacyId, int ClaimId, int PersonId);

    [Fact]
    public async Task Admin_Registers_Calendar_Event_Statement_And_Proposal()
    {
        var seed = await SeedAsync();
        var suffix = Suffix();

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var cycle = await mediator.Send(new RegisterElectionCycleCommand(
                $"Ciclo {suffix}", 2026, 2027));
            Assert.True(cycle.Id > 0);
            Assert.Equal(2026, cycle.StartYear);

            var round = await mediator.Send(new RegisterElectionRoundCommand(
                seed.ElectionId, 1,
                new DateTime(2101, 8, 24, 0, 0, 0, DateTimeKind.Utc), "CNE"));
            Assert.Equal(seed.ElectionId, round.ElectionId);

            var entry = await mediator.Send(new RegisterElectionTimelineEntryCommand(
                seed.ElectionId, new DateTime(2101, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                "Convocatória oficial", "Diário da República", "DR 1/2101"));
            Assert.Equal("Convocatória oficial", entry.Title);

            var politicalEvent = await mediator.Send(new RegisterPoliticalEventCommand(
                new DateTime(2101, 3, 10, 0, 0, 0, DateTimeKind.Utc),
                $"Comício {suffix}", "Grande comício", seed.TerritoryCode, "TVM",
                [new EventEntityLinkInput("person", $"tl-{suffix}", "speaker"),
                 new EventEntityLinkInput("party", $"T-{suffix}", "organizer")]));
            Assert.Equal(2, politicalEvent.EntityLinks.Count);

            var statement = await mediator.Send(new RegisterPublicStatementCommand(
                $"Declaração {suffix}", new DateTime(2101, 3, 11, 0, 0, 0, DateTimeKind.Utc),
                PersonId: seed.PersonId, SourceId: seed.SourceId, SourceReference: "Jornal X"));
            Assert.Equal(seed.PersonId, statement.PersonId);

            var proposal = await mediator.Send(new RegisterProposalCommand(
                $"Proposta {suffix}", CandidateId: seed.CandidacyId,
                PartyId: seed.PartyId, ElectionId: seed.ElectionId,
                Content: "Programa detalhado", SourceReference: "Programa oficial",
                SourceClaimIds: [seed.ClaimId]));
            Assert.Single(proposal.Claims);
        }

        // Fixup EF: links do evento e claims da proposta têm FKs reais.
        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var evt = await db.PoliticalEvents.AsNoTracking()
            .Include(e => e.EntityLinks)
            .FirstAsync(e => e.Title == $"Comício {suffix}");
        Assert.All(evt.EntityLinks, l => Assert.Equal(evt.Id, l.EventId));
        Assert.All(evt.EntityLinks, l => Assert.True(l.EventId > 0));

        var prop = await db.Proposals.AsNoTracking()
            .Include(p => p.Claims)
            .FirstAsync(p => p.Title == $"Proposta {suffix}");
        Assert.All(prop.Claims, c => Assert.Equal(prop.Id, c.ProposalId));
        Assert.All(prop.Claims, c => Assert.True(c.ProposalId > 0));
        Assert.Equal(seed.ClaimId, prop.Claims.Single().SourceClaimId);
    }

    [Fact]
    public async Task Validation_Errors_Are_Enforced()
    {
        var seed = await SeedAsync();
        var suffix = Suffix();

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            // Ciclo: nome vazio → 400; endYear < startYear → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterElectionCycleCommand("  ", 2026, 2027)));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterElectionCycleCommand("X", 2028, 2026)));

            // Ronda/marco: eleição inexistente → 404; number < 1 → 400; título vazio → 400.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterElectionRoundCommand(999999, 1)));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterElectionRoundCommand(seed.ElectionId, 0)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterElectionTimelineEntryCommand(
                    999999, DateTime.UtcNow, "X")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterElectionTimelineEntryCommand(
                    seed.ElectionId, DateTime.UtcNow, "  ")));

            // Evento: título vazio → 400; território inexistente → 404;
            // link sem entityType → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPoliticalEventCommand(DateTime.UtcNow, " ")));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterPoliticalEventCommand(
                    DateTime.UtcNow, "X", TerritoryCode: "NOPE-404")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPoliticalEventCommand(
                    DateTime.UtcNow, "X",
                    Links: [new EventEntityLinkInput(" ", "ref")])));

            // Declaração: vazia → 400; FKs inexistentes → 404.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPublicStatementCommand(" ")));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterPublicStatementCommand("X", PersonId: 999999)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterPublicStatementCommand("X", CandidateId: 999999)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterPublicStatementCommand("X", SourceId: 999999)));

            // Proposta: título vazio → 400; FKs inexistentes → 404; claim inexistente → 404.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterProposalCommand(" ")));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterProposalCommand("X", CandidateId: 999999)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterProposalCommand("X", PartyId: 999999)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterProposalCommand("X", ElectionId: 999999)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterProposalCommand("X", SourceClaimIds: [999999])));
        }
    }

    [Fact]
    public async Task Commands_Require_Admin_Or_Operator()
    {
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterElectionCycleCommand("Anónimo", 2026, 2027)));

            SetUser(scope.ServiceProvider, "Viewer");
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterElectionCycleCommand("Viewer", 2026, 2027)));

            SetUser(scope.ServiceProvider, "Operator");
            var cycle = await mediator.Send(new RegisterElectionCycleCommand(
                $"Ciclo {Suffix()}", 2026, 2027));
            Assert.True(cycle.Id > 0);
        }
    }
}
