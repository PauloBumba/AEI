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
/// CreateMonitorTargetCommand + UpdateMonitorTargetCommand — gestão dos
/// alvos de monitorização (Admin|Operator, auditado). Pipeline completo
/// via factory partilhada.
/// </summary>
[Collection("AeiApi")]
public class MonitorTargetCommandTests(Common.AeiWebApplicationFactory factory)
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
            .FirstOrDefaultAsync(p => p.Code == "facebook");
        if (platform != null) return platform.Id;
        platform = new SocialPlatform("facebook", "Facebook", "requires_credentials");
        db.SocialPlatforms.Add(platform);
        await db.SaveChangesAsync();
        return platform.Id;
    }

    [Fact]
    public async Task Admin_Creates_Target_And_Can_Update_It()
    {
        var platformId = await EnsurePlatformAsync();
        var reference = $"pagina-{Guid.NewGuid():N}";

        int targetId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var created = await mediator.Send(new CreateMonitorTargetCommand(
                platformId, "PAGE", reference, "Página oficial do MPLA",
                CandidateId: 42));
            targetId = created.Id;
            Assert.True(targetId > 0);
        }

        using (var verify = NewScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
            var target = await db.MonitorTargets.AsNoTracking()
                .SingleAsync(t => t.Id == targetId);
            Assert.Equal(platformId, target.PlatformId);
            Assert.Equal("page", target.Kind); // normalizado
            Assert.Equal(reference, target.Reference);
            Assert.Equal("Página oficial do MPLA", target.DisplayName);
            Assert.Equal(42, target.CandidateId);
            Assert.True(target.Active);
        }

        // Update: muda displayName/vínculos/active — kind/reference ficam.
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var ok = await mediator.Send(new UpdateMonitorTargetCommand(
                targetId, "Página oficial do MPLA (pausada)",
                CandidateId: null, PartyId: 7, Active: false));
            Assert.True(ok);
        }

        using (var verify = NewScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
            var target = await db.MonitorTargets.AsNoTracking()
                .SingleAsync(t => t.Id == targetId);
            Assert.Equal("Página oficial do MPLA (pausada)", target.DisplayName);
            Assert.Null(target.CandidateId);
            Assert.Equal(7, target.PartyId);
            Assert.False(target.Active);
            Assert.Equal("page", target.Kind);
            Assert.Equal(reference, target.Reference);
        }
    }

    [Fact]
    public async Task Duplicate_InvalidKind_MissingPlatform_And_NotFound_Fail()
    {
        var platformId = await EnsurePlatformAsync();
        var reference = $"dup-{Guid.NewGuid():N}";

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            await mediator.Send(new CreateMonitorTargetCommand(
                platformId, "keyword", reference));

            // Duplicado plataforma+kind+reference → 409.
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new CreateMonitorTargetCommand(
                    platformId, "keyword", reference)));

            // Kind fora do catálogo → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new CreateMonitorTargetCommand(
                    platformId, "hashtag", $"x-{Guid.NewGuid():N}")));

            // Referência vazia → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new CreateMonitorTargetCommand(
                    platformId, "keyword", "   ")));

            // Plataforma inexistente → 404.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new CreateMonitorTargetCommand(
                    999999, "keyword", $"y-{Guid.NewGuid():N}")));

            // Update em alvo inexistente → 404.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new UpdateMonitorTargetCommand(999999, "x")));
        }
    }

    [Fact]
    public async Task Viewer_And_Anonymous_Are_Rejected()
    {
        var platformId = await EnsurePlatformAsync();

        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new CreateMonitorTargetCommand(
                    platformId, "term", $"anon-{Guid.NewGuid():N}")));
        }

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new UpdateMonitorTargetCommand(1, "x")));
        }
    }

    [Fact]
    public async Task Writes_Are_Audited()
    {
        var platformId = await EnsurePlatformAsync();
        var reference = $"audit-{Guid.NewGuid():N}";

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new CreateMonitorTargetCommand(
                platformId, "theme", reference, "Tema monitorizado"));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "CreateMonitorTargetCommand"
                && a.EntityType == "MonitorTarget")
            .OrderByDescending(a => a.At)
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Equal("ops@aei.test", audit.Actor);
    }
}
