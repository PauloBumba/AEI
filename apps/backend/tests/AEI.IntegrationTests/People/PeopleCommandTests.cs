using System.Security.Claims;
using AEI.Application.People.Commands;
using AEI.Domain.Electoral;
using AEI.Domain.People;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.People;

/// <summary>
/// Write-side do núcleo identitário (DOMAIN_MODEL.md §2) —
/// RegisterPerson + mandatos + vínculos partidários + candidaturas
/// formais + biografia + posições + histórico partidário + coligações.
/// Admin|Operator, auditado, cache "people" invalidado.
/// </summary>
[Collection("AeiApi")]
public class PeopleCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "people@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    private static string Suffix() => Guid.NewGuid().ToString("N")[..8];

    /// <summary>Semear Election + Party directamente (contexto Electoral é read-only para writes manuais).</summary>
    private async Task<(int ElectionId, int PartyId)> SeedElectoralAsync()
    {
        using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var suffix = Suffix();

        var election = new Election(2098, $"presidencial-{suffix}",
            new DateTime(2098, 8, 24, 0, 0, 0, DateTimeKind.Utc), null, "CNE");
        var party = new PoliticalParty($"P{suffix}", $"Partido {suffix}");
        db.Elections.Add(election);
        db.PoliticalParties.Add(party);
        await db.SaveChangesAsync();
        return (election.Id, party.Id);
    }

    [Fact]
    public async Task Admin_Registers_Person_And_All_Details()
    {
        var (electionId, partyId) = await SeedElectoralAsync();
        var slug = $"p-{Suffix()}";

        int personId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var person = await mediator.Send(new RegisterPersonCommand(
                "  Pessoa Teste  ", slug,
                new DateTime(1970, 5, 1, 0, 0, 0, DateTimeKind.Utc), "Biografia base"));
            Assert.True(person.Id > 0);
            personId = person.Id;

            var mandate = await mediator.Send(new AddMandateCommand(
                personId, "PRESIDENTE",
                new DateTime(2022, 9, 24, 0, 0, 0, DateTimeKind.Utc), null,
                ElectionId: electionId));
            Assert.Equal("presidente", mandate.Office);
            Assert.Equal(electionId, mandate.ElectionId);

            var membership = await mediator.Send(new AddPartyMembershipCommand(
                personId, partyId, Role: "leader"));
            Assert.Equal(partyId, membership.PartyId);

            var candidacy = await mediator.Send(new AddElectionCandidacyCommand(
                personId, electionId, "ELECTED", partyId));
            Assert.Equal("elected", candidacy.Status);

            var bio = await mediator.Send(new AddBiographySectionCommand(
                personId, "Formação", "Licenciatura em Direito", "CNE bio"));
            Assert.Equal("Formação", bio.Section);

            var position = await mediator.Send(new AddPoliticalPositionCommand(
                personId, "Soberania nacional", new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc),
                "Declaração de campanha", "Jornal de Angola"));
            Assert.Equal("Soberania nacional", position.Position);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var stored = await db.People.AsNoTracking()
            .Include(p => p.Mandates).Include(p => p.Memberships)
            .Include(p => p.Candidacies).Include(p => p.BiographySections)
            .Include(p => p.Positions)
            .FirstAsync(p => p.Id == personId);
        Assert.Single(stored.Mandates);
        Assert.Single(stored.Memberships);
        Assert.Single(stored.Candidacies);
        Assert.Single(stored.BiographySections);
        Assert.Single(stored.Positions);
    }

    [Fact]
    public async Task PartyHistory_And_Coalition_With_Members()
    {
        var (electionId, partyId) = await SeedElectoralAsync();
        var suffix = Suffix();
        int secondPartyId;

        using (var scope = NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var party2 = new PoliticalParty($"Q{suffix}", $"Partido Dois {suffix}");
            db.PoliticalParties.Add(party2);
            await db.SaveChangesAsync();
            secondPartyId = party2.Id;
        }

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var history = await mediator.Send(new RegisterPartyHistoryCommand(
                partyId, "FOUNDED", "Fundação do partido",
                new DateTime(1991, 5, 1, 0, 0, 0, DateTimeKind.Utc), "Decreto 12/91"));
            Assert.Equal("founded", history.EventType);

            var coalition = await mediator.Send(new RegisterCoalitionCommand(
                $"Coligação {suffix}", electionId, [partyId, secondPartyId]));
            Assert.True(coalition.Id > 0);
            Assert.Equal(2, coalition.Members.Count);
        }

        // Fixup: os membros gravados têm a FK real da coligação (não 0).
        using var verify = NewScope();
        var db2 = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var stored = await db2.Coalitions.AsNoTracking()
            .Include(c => c.Members)
            .FirstAsync(c => c.Name == $"Coligação {suffix}");
        Assert.Equal(2, stored.Members.Count);
        Assert.All(stored.Members, m =>
        {
            Assert.Equal(stored.Id, m.CoalitionId);
            Assert.True(m.CoalitionId > 0);
            Assert.Contains(m.PartyId, new[] { partyId, secondPartyId });
        });
    }

    [Fact]
    public async Task Validation_Errors_Are_Enforced()
    {
        var (electionId, partyId) = await SeedElectoralAsync();
        var suffix = Suffix();
        int personId;

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var person = await mediator.Send(new RegisterPersonCommand($"Pessoa {suffix}", $"p-{suffix}"));
            personId = person.Id;

            // Slug duplicado (CI) → 409; nome vazio → 400; nascimento futuro → 400.
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new RegisterPersonCommand("Outra", $"P-{suffix}")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPersonCommand("  ")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPersonCommand("Futura",
                    BirthDate: DateTime.UtcNow.AddDays(1))));

            // Pessoa inexistente → 404; cargo vazio → 400; período invertido → 400.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new AddMandateCommand(999999, "presidente")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new AddMandateCommand(personId, "  ")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new AddMandateCommand(personId, "presidente",
                    new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc))));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new AddMandateCommand(personId, "presidente", ElectionId: 999999)));

            // Partido inexistente → 404; status inválido → 400; eleição inexistente → 404.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new AddPartyMembershipCommand(personId, 999999)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new AddElectionCandidacyCommand(personId, 999999)));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new AddElectionCandidacyCommand(personId, electionId, "candidato")));

            // Biografia/secção vazia → 400; histórico sem fonte → 400; tipo inválido → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new AddBiographySectionCommand(personId, "", "conteúdo")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPartyHistoryCommand(partyId, "founded", "desc")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterPartyHistoryCommand(partyId, "inexistente", "desc", SourceReference: "x")));

            // Coligação: nome vazio → 400; partido inexistente → 404; duplicados → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterCoalitionCommand("  ")));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterCoalitionCommand("X", PartyIds: [999999])));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterCoalitionCommand("Y", PartyIds: [partyId, partyId])));
        }
    }

    [Fact]
    public async Task Commands_Require_Admin_Or_Operator()
    {
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            // Anónimo → UnauthorizedAccess (401).
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterPersonCommand("Anónimo")));

            // Viewer → 401.
            SetUser(scope.ServiceProvider, "Viewer");
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterPersonCommand("Viewer")));

            // Operator passa na autorização (erro de domínio, não de auth).
            SetUser(scope.ServiceProvider, "Operator");
            var person = await mediator.Send(new RegisterPersonCommand($"Op {Suffix()}"));
            Assert.True(person.Id > 0);
        }
    }
}
