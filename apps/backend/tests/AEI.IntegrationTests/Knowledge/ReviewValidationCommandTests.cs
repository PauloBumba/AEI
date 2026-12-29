using System.Security.Claims;
using AEI.Application.Knowledge.Commands;
using AEI.Domain.Governance;
using AEI.Domain.Knowledge;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Knowledge;

/// <summary>
/// ReviewValidationCommand — decisão do revisor humano na fila editorial.
/// Pipeline completo via factory partilhada: AuthorizationBehavior
/// (Admin|Operator), TransactionBehavior (commit) e AuditBehavior
/// (AuditLog atómico). Reviewer vem do contexto autenticado.
/// </summary>
[Collection("AeiApi")]
public class ReviewValidationCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "reviewer@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    private async Task<int> SeedPendingAsync()
    {
        using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var record = new ValidationRecord("publication", 777001,
            DateTime.UtcNow.AddMinutes(-30), status: "pending");
        db.ValidationRecords.Add(record);
        await db.SaveChangesAsync();
        return record.Id;
    }

    [Fact]
    public async Task Admin_Can_Approve_Pending_Validation()
    {
        var id = await SeedPendingAsync();

        using var scope = NewScope();
        SetUser(scope.ServiceProvider, "Admin");
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var ok = await mediator.Send(
            new ReviewValidationCommand(id, "approved", "Fonte verificada no CNE"));
        Assert.True(ok);

        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var record = await db.ValidationRecords.AsNoTracking()
            .SingleAsync(v => v.Id == id);
        Assert.Equal("approved", record.Status);
        Assert.Equal("reviewer@aei.test", record.Reviewer);
        Assert.Equal("Fonte verificada no CNE", record.Notes);
        Assert.True(record.ReviewedAt > DateTime.UtcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task Operator_Can_Reject_And_ReviewDecision_Is_Audited()
    {
        var id = await SeedPendingAsync();

        using var scope = NewScope();
        SetUser(scope.ServiceProvider, "Operator");
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await mediator.Send(new ReviewValidationCommand(id, "rejected", "Duplicado"));

        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var record = await db.ValidationRecords.AsNoTracking()
            .SingleAsync(v => v.Id == id);
        Assert.Equal("rejected", record.Status);

        // AuditBehavior: decisão editorial fica na trilha imutável.
        var audit = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "ReviewValidationCommand"
                && a.EntityType == "ValidationRecord")
            .OrderByDescending(a => a.At)
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Equal("reviewer@aei.test", audit.Actor);
    }

    [Fact]
    public async Task Anonymous_And_Viewer_Are_Rejected()
    {
        var id = await SeedPendingAsync();

        using (var scope = NewScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new ReviewValidationCommand(id, "approved")));
        }

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new ReviewValidationCommand(id, "approved")));
        }

        // Rejeitado → nada foi decidido.
        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var record = await db.ValidationRecords.AsNoTracking()
            .SingleAsync(v => v.Id == id);
        Assert.Equal("pending", record.Status);
    }

    [Fact]
    public async Task Invalid_Decision_And_Missing_Record_Fail()
    {
        var id = await SeedPendingAsync();

        using var scope = NewScope();
        SetUser(scope.ServiceProvider, "Admin");
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            mediator.Send(new ReviewValidationCommand(id, "pending")));
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            mediator.Send(new ReviewValidationCommand(999999, "approved")));

        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var record = await db.ValidationRecords.AsNoTracking()
            .SingleAsync(v => v.Id == id);
        Assert.Equal("pending", record.Status); // falha não muta
    }
}
