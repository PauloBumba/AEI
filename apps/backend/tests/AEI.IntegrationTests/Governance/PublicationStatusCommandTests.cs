using System.Security.Claims;
using AEI.Application.Governance.Commands;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Governance;

/// <summary>
/// ChangePublicationStatusCommand — máquina de estados de publicação
/// draft→review→published|archived, append-only com autor
/// (Admin|Operator, auditado). Pipeline completo.
/// </summary>
[Collection("AeiApi")]
public class PublicationStatusCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "gov@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    [Fact]
    public async Task Operator_Walks_The_Publication_State_Machine()
    {
        var entityType = $"test-entity-{Guid.NewGuid():N}";
        var entityId = Random.Shared.Next(100000, 999999);

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            // Sem registo = draft implícito → review é a única saída útil.
            var review = await mediator.Send(new ChangePublicationStatusCommand(
                entityType, entityId, "REVIEW"));
            Assert.Equal("review", review.Status);
            Assert.Equal("gov@aei.test", review.ChangedBy);

            var published = await mediator.Send(new ChangePublicationStatusCommand(
                entityType, entityId, "published"));
            Assert.Equal("published", published.Status);

            var archived = await mediator.Send(new ChangePublicationStatusCommand(
                entityType, entityId, "archived"));
            Assert.Equal("archived", archived.Status);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var records = await db.PublicationStatusRecords.AsNoTracking()
            .Where(s => s.EntityType == entityType && s.EntityId == entityId)
            .OrderBy(s => s.ChangedAt).ThenBy(s => s.Id)
            .ToListAsync();
        // Append-only: 3 registos datados, nunca UPDATE.
        Assert.Equal(3, records.Count);
        Assert.Equal(["review", "published", "archived"],
            records.Select(r => r.Status).ToArray());
        Assert.All(records, r => Assert.Equal("gov@aei.test", r.ChangedBy));
    }

    [Fact]
    public async Task Illegal_Transitions_And_Invalid_Input_Are_Rejected()
    {
        var entityType = $"test-illegal-{Guid.NewGuid():N}";
        var entityId = Random.Shared.Next(100000, 999999);

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            // draft implícito → published directo = 409 (nada publicado sem revisão).
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new ChangePublicationStatusCommand(
                    entityType, entityId, "published")));

            // draft → draft também é ilegal (auto-transição sem efeito).
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new ChangePublicationStatusCommand(
                    entityType, entityId, "draft")));

            // Leva a archived; archived → published é ilegal, archived → review é legal.
            await mediator.Send(new ChangePublicationStatusCommand(
                entityType, entityId, "archived"));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new ChangePublicationStatusCommand(
                    entityType, entityId, "published")));

            // Status inválido / entityType vazio / entityId inválido → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new ChangePublicationStatusCommand(
                    entityType, entityId, "live")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new ChangePublicationStatusCommand(
                    " ", entityId, "review")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new ChangePublicationStatusCommand(
                    entityType, 0, "review")));
        }
    }

    // Separado: IHttpContextAccessor é AsyncLocal.
    [Fact]
    public async Task Anonymous_And_Viewer_Are_Rejected()
    {
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new ChangePublicationStatusCommand(
                    "x", 1, "review")));
        }
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new ChangePublicationStatusCommand(
                    "x", 1, "review")));
        }
    }

    [Fact]
    public async Task Writes_Are_Audited()
    {
        var entityType = $"test-audit-{Guid.NewGuid():N}";

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new ChangePublicationStatusCommand(
                entityType, Random.Shared.Next(100000, 999999), "review"));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "ChangePublicationStatusCommand"
                && a.EntityType == "PublicationStatusRecord")
            .OrderByDescending(a => a.At)
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Equal("gov@aei.test", audit.Actor);
    }
}
