using System.Security.Claims;
using AEI.Application.Knowledge.Commands;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Knowledge;

/// <summary>
/// RecordSourceCollectionCommand + RecordSourceHistoryCommand +
/// auto-histórico dos comandos de catálogo (added|updated|policy_change).
/// Pipeline completo.
/// </summary>
[Collection("AeiApi")]
public class SourceCollectionCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "ops@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    [Fact]
    public async Task Catalog_Writes_Auto_Record_Source_History()
    {
        var name = $"Fonte Hist {Guid.NewGuid():N}";
        int sourceId;

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var source = await mediator.Send(new RegisterDataSourceCommand(
                name, "official"));
            sourceId = source.Id;
            await mediator.Send(new UpdateDataSourceCommand(
                sourceId, ReliabilityNote: "Fonte primária"));
            await mediator.Send(new SetSourceAccessPolicyCommand(
                sourceId, "public", "Site oficial aberto"));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var history = await db.SourceUpdateHistories.AsNoTracking()
            .Where(h => h.SourceId == sourceId)
            .OrderBy(h => h.At)
            .ToListAsync();

        // Três entradas automáticas — e o SourceId do "added" é o real
        // (fixup EF, não 0 — source.Id ainda não existia no register).
        Assert.Equal(3, history.Count);
        Assert.All(history, h => Assert.Equal(sourceId, h.SourceId));
        Assert.Equal("added", history[0].ChangeType);
        Assert.Equal("updated", history[1].ChangeType);
        Assert.Equal("policy_change", history[2].ChangeType);
        Assert.Contains("public", history[2].Notes);
    }

    [Fact]
    public async Task Record_Collection_And_Manual_History()
    {
        var name = $"Fonte Coll {Guid.NewGuid():N}";
        int sourceId;

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var source = await mediator.Send(new RegisterDataSourceCommand(
                name, "news"));
            sourceId = source.Id;

            var running = await mediator.Send(new RecordSourceCollectionCommand(
                sourceId, Status: "RUNNING"));
            Assert.True(running.Id > 0);
            Assert.Equal(sourceId, running.SourceId);
            Assert.Equal("running", running.Status);
            Assert.Null(running.FinishedAt);

            var finished = await mediator.Send(new RecordSourceCollectionCommand(
                sourceId, Status: "success", ItemsCollected: 42,
                FinishedAt: DateTime.UtcNow.AddMinutes(-1)));
            Assert.Equal(42, finished.ItemsCollected);

            var entry = await mediator.Send(new RecordSourceHistoryCommand(
                sourceId, "REMOVED", "Fonte suspensa editorialmente"));
            Assert.True(entry.Id > 0);
            Assert.Equal("removed", entry.ChangeType);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var collections = await db.SourceCollections.AsNoTracking()
            .Where(c => c.SourceId == sourceId)
            .OrderBy(c => c.StartedAt)
            .ToListAsync();
        Assert.Equal(2, collections.Count);
        Assert.Equal("success", collections[1].Status);
        Assert.Equal(42, collections[1].ItemsCollected);

        var manual = await db.SourceUpdateHistories.AsNoTracking()
            .Where(h => h.SourceId == sourceId && h.ChangeType == "removed")
            .SingleAsync();
        Assert.Equal("Fonte suspensa editorialmente", manual.Notes);
    }

    [Fact]
    public async Task Validation_Errors_Are_Enforced()
    {
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var source = await mediator.Send(new RegisterDataSourceCommand(
                $"Fonte Val {Guid.NewGuid():N}", "survey"));

            // Fonte inexistente → 404 nos dois comandos.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RecordSourceCollectionCommand(999999)));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RecordSourceHistoryCommand(999999, "added")));

            // Status/changeType inválidos → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordSourceCollectionCommand(
                    source.Id, Status: "weird")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordSourceHistoryCommand(
                    source.Id, "renamed")));

            // Itens negativos / FinishedAt futuro → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordSourceCollectionCommand(
                    source.Id, ItemsCollected: -1)));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordSourceCollectionCommand(
                    source.Id, FinishedAt: DateTime.UtcNow.AddDays(1))));
        }
    }
}
