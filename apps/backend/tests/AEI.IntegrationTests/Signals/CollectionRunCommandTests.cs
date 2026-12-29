using System.Security.Claims;
using AEI.Application.Signals.Commands;
using AEI.Domain.Signals;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Signals;

/// <summary>
/// RecordCollectionRunCommand + CompleteCollectionRunCommand — registo
/// e fecho de corridas do pipeline de recolha (Admin|Operator,
/// auditado). Pipeline completo via factory partilhada.
/// </summary>
[Collection("AeiApi")]
public class CollectionRunCommandTests(Common.AeiWebApplicationFactory factory)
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

    private async Task<int> EnsurePlatformAsync()
    {
        using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var platform = await db.SocialPlatforms
            .FirstOrDefaultAsync(p => p.Code == "x");
        if (platform != null) return platform.Id;
        platform = new SocialPlatform("x", "X (Twitter)", "requires_credentials");
        db.SocialPlatforms.Add(platform);
        await db.SaveChangesAsync();
        return platform.Id;
    }

    [Fact]
    public async Task Operator_Records_Running_Run_And_Then_Completes_It()
    {
        var platformId = await EnsurePlatformAsync();

        int runId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var run = await mediator.Send(new RecordCollectionRunCommand(
                platformId, "aei-collector-x", Status: "RUNNING",
                CorrelationId: $"corr-{Guid.NewGuid():N}"));
            runId = run.Id;
            Assert.True(runId > 0);
            Assert.Equal("running", run.Status);
            Assert.Null(run.FinishedAt);
        }

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var ok = await mediator.Send(new CompleteCollectionRunCommand(
                runId, "OK", ItemsCollected: 137, ItemsRejected: 3,
                Error: null));
            Assert.True(ok);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var stored = await db.CollectionRuns.AsNoTracking()
            .SingleAsync(r => r.Id == runId);
        Assert.Equal("ok", stored.Status);
        Assert.Equal(137, stored.ItemsCollected);
        Assert.Equal(3, stored.ItemsRejected);
        Assert.NotNull(stored.FinishedAt);
    }

    [Fact]
    public async Task Record_Validates_Platform_Target_And_Fields()
    {
        var platformId = await EnsurePlatformAsync();
        int targetId;
        using (var scope = NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            var platform = await db.SocialPlatforms.AsNoTracking()
                .FirstAsync(p => p.Id == platformId);
            var target = new MonitorTarget(platformId, "keyword",
                $"kw-{Guid.NewGuid():N}", "Alvo de teste");
            db.MonitorTargets.Add(target);
            await db.SaveChangesAsync();
            targetId = target.Id;
        }

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            // Caminho feliz com alvo válido.
            var run = await mediator.Send(new RecordCollectionRunCommand(
                platformId, "aei-collector-x", TargetId: targetId,
                Status: "failed", FinishedAt: DateTime.UtcNow.AddMinutes(-5),
                ItemsCollected: 10, Error: "rate limit"));
            Assert.Equal(targetId, run.TargetId);
            Assert.Equal("failed", run.Status);
            Assert.Equal("rate limit", run.Error);

            // Erros.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordCollectionRunCommand(
                    platformId, "  "))); // collectorName vazio
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordCollectionRunCommand(
                    platformId, "c", Status: "done"))); // status inválido
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordCollectionRunCommand(
                    platformId, "c", ItemsCollected: -5)));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RecordCollectionRunCommand(
                    platformId, "c",
                    FinishedAt: DateTime.UtcNow.AddDays(1))));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RecordCollectionRunCommand(
                    999999, "c"))); // plataforma inexistente
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RecordCollectionRunCommand(
                    platformId, "c", TargetId: 999999))); // alvo inexistente
        }
    }

    [Fact]
    public async Task Complete_Enforces_Terminal_Transition()
    {
        var platformId = await EnsurePlatformAsync();
        int runId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var run = await mediator.Send(new RecordCollectionRunCommand(
                platformId, "aei-collector-x", Status: "running"));
            runId = run.Id;

            // Status não-terminal → 400; corrida inexistente → 404.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new CompleteCollectionRunCommand(runId, "running")));
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new CompleteCollectionRunCommand(999999, "ok")));
        }

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new CompleteCollectionRunCommand(
                runId, "requires_credentials", Error: "sem token"));

            // Segunda tentativa → 409 (já não está running).
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new CompleteCollectionRunCommand(runId, "ok")));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var stored = await db.CollectionRuns.AsNoTracking()
            .SingleAsync(r => r.Id == runId);
        Assert.Equal("requires_credentials", stored.Status);
        Assert.Equal("sem token", stored.Error);
    }

    // Separado: IHttpContextAccessor é AsyncLocal — SetUser noutro
    // método contaminaria os scopes anónimos.
    [Fact]
    public async Task Anonymous_And_Viewer_Are_Rejected()
    {
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RecordCollectionRunCommand(1, "c")));
        }
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new CompleteCollectionRunCommand(1, "ok")));
        }
    }
}
