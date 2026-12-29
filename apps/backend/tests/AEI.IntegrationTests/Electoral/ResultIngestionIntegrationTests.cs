using System.Security.Claims;
using AEI.Application.Common;
using AEI.Application.Electoral.Commands;
using AEI.Domain.Electoral;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Electoral;

/// <summary>
/// Ingestão versionada de resultados (PublishElectoralResultsCommand)
/// contra PostgreSQL real + pipeline completo (Authorization →
/// Transaction → outbox). Prova: supersedes sem UPDATE, evento
/// ResultPublishedDomainEvent no outbox na mesma transação, e as
/// validações honestas (versão inválida, lote vazio, duplicados,
/// eleição inexistente, roles).
/// </summary>
[Collection("AeiApi")]
public class ResultIngestionIntegrationTests(Common.AeiWebApplicationFactory factory)
{
    private const int ElectionYear = 2099; // ano único — não colide com outros testes

    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "ingest@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    private async Task<(int ElectionId, int CandidacyId, int ProvinceId)> SeedAsync()
    {
        using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();

        var election = new Election(ElectionYear, "presidencial",
            new DateTime(ElectionYear, 8, 24, 0, 0, 0, DateTimeKind.Utc), null, "CNE");
        var party = new PoliticalParty("TST", "Partido de Teste");
        var province = new Province("TST", "Província Teste");
        db.Elections.Add(election);
        db.PoliticalParties.Add(party);
        db.Provinces.Add(province);
        await db.SaveChangesAsync();

        var candidacy = new Candidacy("Candidato Teste", "Candidato Teste",
            partyId: party.Id, electionId: election.Id);
        db.Candidacies.Add(candidacy);
        await db.SaveChangesAsync();

        return (election.Id, candidacy.Id, province.Id);
    }

    [Fact]
    public async Task Publish_Creates_Versioned_Rows_And_Outbox_Event()
    {
        var (electionId, candidacyId, provinceId) = await SeedAsync();

        int published;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, AeiRoles.Operator);
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            published = await mediator.Send(new PublishElectoralResultsCommand(
                electionId, "provisorio",
                [new ResultIngestRow(provinceId, candidacyId, 1, null, 1000, 55.5m)],
                SourceReference: "CNE test"));
        }

        Assert.Equal(1, published);

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();

        var row = await db.ElectoralResults.AsNoTracking()
            .SingleAsync(r => r.ElectionId == electionId && r.ProvinceId == provinceId);
        Assert.Equal("provisorio", row.Version);
        Assert.Null(row.SupersedesId); // primeira versão não substitui nada
        Assert.Equal(1000, row.Votes);

        // Evento no outbox na mesma transação dos dados.
        var outbox = await db.OutboxMessages.AsNoTracking()
            .Where(m => m.EventType == "ResultPublishedDomainEvent")
            .OrderByDescending(m => m.CreateDateTime)
            .FirstAsync();
        Assert.Contains("\"ElectionId\":" + electionId, outbox.Payload);
        Assert.Contains("\"ResultVersion\":\"provisorio\"", outbox.Payload);
    }

    [Fact]
    public async Task Publish_Second_Version_Supersedes_Without_Update()
    {
        var (electionId, candidacyId, provinceId) = await SeedAsync();

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, AeiRoles.Admin);
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            await mediator.Send(new PublishElectoralResultsCommand(
                electionId, "provisorio",
                [new ResultIngestRow(provinceId, candidacyId, 1, null, 1000, 55.5m)]));

            await mediator.Send(new PublishElectoralResultsCommand(
                electionId, "definitivo",
                [new ResultIngestRow(provinceId, candidacyId, 1, null, 1010, 55.6m)]));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();

        var all = await db.ElectoralResults.AsNoTracking()
            .Where(r => r.ElectionId == electionId && r.ProvinceId == provinceId)
            .OrderBy(r => r.Id).ToListAsync();

        Assert.Equal(2, all.Count); // histórico preservado — nunca UPDATE
        Assert.Null(all[0].SupersedesId);
        Assert.Equal(all[0].Id, all[1].SupersedesId);
        Assert.Equal("definitivo", all[1].Version);
        Assert.Equal(1000, all[0].Votes); // a versão antiga mantém os valores originais

        // Só a versão definitiva é "corrente".
        var current = await db.ElectoralResults.AsNoTracking()
            .Where(r => r.ElectionId == electionId)
            .ToListAsync();
        var supersededIds = current.Where(r => r.SupersedesId != null).Select(r => r.SupersedesId!.Value);
        Assert.Single(current, r => !supersededIds.Contains(r.Id));
    }

    [Fact]
    public async Task Publish_Different_VoteCategory_Does_Not_Supersede()
    {
        var (electionId, candidacyId, provinceId) = await SeedAsync();

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, AeiRoles.Admin);
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            await mediator.Send(new PublishElectoralResultsCommand(
                electionId, "definitivo",
                [new ResultIngestRow(provinceId, candidacyId, 1, "validos", 1000, null)]));
            await mediator.Send(new PublishElectoralResultsCommand(
                electionId, "definitivo",
                [new ResultIngestRow(provinceId, candidacyId, 1, "brancos", 20, null)]));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var rows = await db.ElectoralResults.AsNoTracking()
            .Where(r => r.ElectionId == electionId).ToListAsync();

        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Null(r.SupersedesId)); // categorias distintas não se substituem
        Assert.Contains(rows, r => r.VoteCategory == "brancos");
    }

    [Fact]
    public async Task Publish_Invalid_Version_Throws_ArgumentException()
    {
        var (electionId, candidacyId, provinceId) = await SeedAsync();

        using var scope = NewScope();
        SetUser(scope.ServiceProvider, AeiRoles.Admin);
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            mediator.Send(new PublishElectoralResultsCommand(
                electionId, "inexistente",
                [new ResultIngestRow(provinceId, candidacyId, 1, null, 1, null)])));
    }

    [Fact]
    public async Task Publish_Duplicate_Key_In_Batch_Throws()
    {
        var (electionId, candidacyId, provinceId) = await SeedAsync();

        using var scope = NewScope();
        SetUser(scope.ServiceProvider, AeiRoles.Admin);
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            mediator.Send(new PublishElectoralResultsCommand(
                electionId, "provisorio",
                [
                    new ResultIngestRow(provinceId, candidacyId, 1, null, 1, null),
                    new ResultIngestRow(provinceId, candidacyId, 1, null, 2, null),
                ])));
    }

    [Fact]
    public async Task Publish_Empty_Batch_And_Unknown_Election_Throw()
    {
        var (electionId, candidacyId, provinceId) = await SeedAsync();

        using var scope = NewScope();
        SetUser(scope.ServiceProvider, AeiRoles.Admin);
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            mediator.Send(new PublishElectoralResultsCommand(
                electionId, "provisorio", [])));

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            mediator.Send(new PublishElectoralResultsCommand(
                999_999, "provisorio",
                [new ResultIngestRow(provinceId, candidacyId, 1, null, 1, null)])));
    }

    [Fact]
    public async Task Publish_Requires_Operator_Or_Admin()
    {
        var (electionId, candidacyId, provinceId) = await SeedAsync();

        using var anon = NewScope();
        var anonMediator = anon.ServiceProvider.GetRequiredService<IMediator>();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            anonMediator.Send(new PublishElectoralResultsCommand(
                electionId, "provisorio",
                [new ResultIngestRow(provinceId, candidacyId, 1, null, 1, null)])));

        using var viewer = NewScope();
        SetUser(viewer.ServiceProvider, AeiRoles.Viewer);
        var viewerMediator = viewer.ServiceProvider.GetRequiredService<IMediator>();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            viewerMediator.Send(new PublishElectoralResultsCommand(
                electionId, "provisorio",
                [new ResultIngestRow(provinceId, candidacyId, 1, null, 1, null)])));
    }
}
