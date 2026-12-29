using System.Security.Claims;
using AEI.Application.Governance.Queries;
using AEI.Domain.Governance;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Governance;

/// <summary>
/// Bounded context Governance — queries CQRS contra PostgreSQL real via
/// factory partilhada (pipeline completo: AuthorizationBehavior aplica
/// IAuthorizedRequest). Prova: auditoria restrita a Admin|Operator,
/// estados de publicação e papéis públicos, ordenação e filtros.
/// </summary>
[Collection("AeiApi")]
public class GovernanceIntegrationTests(Common.AeiWebApplicationFactory factory)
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

    private async Task SeedAsync()
    {
        using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var now = DateTime.UtcNow;

        // Seed idempotente POR ENTRADA — a fábrica partilhada corre
        // comandos de outros testes que o AuditBehavior regista em
        // AuditLogs; um AnyAsync() na tabela saltaria o seed inteiro.
        if (!await db.AuditLogs.AnyAsync(a => a.Action == "publish"))
        {
            db.AuditLogs.AddRange(
                new AuditLog("system", "import", "ElectoralResult", now.AddHours(-2),
                    entityId: 10, beforeJson: null, afterJson: "{\"rows\":5}"),
                new AuditLog("admin@aei.test", "publish", "Document", now.AddHours(-1),
                    entityId: 42, beforeJson: "{\"status\":\"draft\"}",
                    afterJson: "{\"status\":\"published\"}"));
            await db.SaveChangesAsync();
        }

        // Idempotente por entrada — comandos de outros testes na
        // fábrica partilhada também escrevem PublicationStatusRecords.
        if (!await db.PublicationStatusRecords.AnyAsync(
                s => s.EntityType == "Document" && s.EntityId == 42))
        {
            db.PublicationStatusRecords.AddRange(
                new PublicationStatusRecord("Document", 42, "published", now.AddHours(-1), "admin"),
                new PublicationStatusRecord("Document", 43, "draft", now.AddHours(-3), "editor"),
                new PublicationStatusRecord("SourceClaim", 7, "review", now.AddHours(-5)));
            await db.SaveChangesAsync();
        }

        if (!await db.ValidationRecords.AnyAsync())
        {
            db.ValidationRecords.AddRange(
                new AEI.Domain.Knowledge.ValidationRecord("claim", 1, now.AddHours(-1),
                    status: "pending", notes: "Aguardando revisor"),
                new AEI.Domain.Knowledge.ValidationRecord("extraction", 5, now.AddHours(-6),
                    status: "approved", reviewer: "editor@aei.ao"));
            await db.SaveChangesAsync();
        }

        if (!await db.Roles.AnyAsync())
        {
            var admin = new Role("admin", "Administrador total");
            var viewer = new Role("viewer", "Só leitura");
            db.Roles.AddRange(admin, viewer);
            await db.SaveChangesAsync();
            db.Permissions.AddRange(
                new Permission(admin.Id, "results.write"),
                new Permission(admin.Id, "sources.manage"),
                new Permission(viewer.Id, "documents.read"));
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Audit_Anonymous_And_Viewer_Are_Rejected()
    {
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new GetAuditLogQuery()));
        }

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new GetAuditLogQuery()));
        }
    }

    [Fact]
    public async Task Audit_Admin_Returns_Entries_Desc_WithFilters()
    {
        await SeedAsync();

        using var scope = NewScope();
        SetUser(scope.ServiceProvider, "Admin");
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var all = await mediator.Send(new GetAuditLogQuery());
        Assert.True(all.Count >= 2);
        // A fábrica partilhada corre comandos de outros testes que o
        // AuditBehavior regista — as entradas semeadas já não são
        // necessariamente as mais recentes. Verifica-se a ordem
        // relativa: publish (-1h) antes de import (-2h).
        var actions = all.Select(a => a.Action).ToList();
        var publishIndex = actions.IndexOf("publish");
        var importIndex = actions.IndexOf("import");
        Assert.True(publishIndex >= 0 && importIndex > publishIndex);
        var publish = all[publishIndex];
        Assert.Equal("admin@aei.test", publish.Actor);
        Assert.Equal("{\"status\":\"published\"}", publish.AfterJson);

        var byEntity = await mediator.Send(
            new GetAuditLogQuery(EntityType: "Document", EntityId: 42));
        var single = Assert.Single(byEntity);
        Assert.Equal("publish", single.Action);

        var byAction = await mediator.Send(new GetAuditLogQuery(Action: "import"));
        Assert.All(byAction, e => Assert.Equal("import", e.Action));
    }

    [Fact]
    public async Task PublicationStatus_Public_OrderedDesc_WithFilters()
    {
        await SeedAsync();

        using var scope = NewScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Filtrado por EntityType — a fábrica partilhada corre comandos
        // de outros testes que acrescentam PublicationStatusRecords;
        // uma query sem filtro seria poluída por registos mais recentes.
        var all = await mediator.Send(
            new GetPublicationStatusesQuery(EntityType: "Document"));
        Assert.True(all.Count >= 2);
        Assert.Equal("published", all[0].Status); // -1h antes de draft -3h

        var published = await mediator.Send(
            new GetPublicationStatusesQuery(Status: "published"));
        Assert.All(published, s => Assert.Equal("published", s.Status));

        var byType = await mediator.Send(
            new GetPublicationStatusesQuery(EntityType: "SourceClaim"));
        var single = Assert.Single(byType);
        Assert.Equal("review", single.Status);
        Assert.Null(single.ChangedBy); // honesto: sistema não registou autor
    }

    [Fact]
    public async Task ValidationQueue_Restricted_To_Admin_And_Operator()
    {
        await SeedAsync();

        // Anónimo → 401
        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new AEI.Application.Knowledge.Queries.GetValidationRecordsQuery()));
        }

        // Viewer → 401 (fila editorial não é leitura pública)
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new AEI.Application.Knowledge.Queries.GetValidationRecordsQuery()));
        }

        // Admin → pendências primeiro, filtro por status funciona
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var all = await mediator.Send(
                new AEI.Application.Knowledge.Queries.GetValidationRecordsQuery());
            Assert.True(all.Count >= 2);
            Assert.Equal("pending", all[0].Status); // -1h mais recente

            var pending = await mediator.Send(
                new AEI.Application.Knowledge.Queries.GetValidationRecordsQuery(Status: "pending"));
            Assert.All(pending, v => Assert.Equal("pending", v.Status));
        }
    }

    [Fact]
    public async Task Roles_ReturnsPermissions_Ordered()
    {
        await SeedAsync();

        using var scope = NewScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var roles = await mediator.Send(new GetRolesQuery());
        var admin = Assert.Single(roles, r => r.Name == "admin");
        Assert.Equal(["results.write", "sources.manage"], admin.Permissions);

        var viewer = Assert.Single(roles, r => r.Name == "viewer");
        Assert.Equal(["documents.read"], viewer.Permissions);
    }
}
