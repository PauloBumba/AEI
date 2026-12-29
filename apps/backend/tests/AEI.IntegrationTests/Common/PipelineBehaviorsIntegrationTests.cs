using System.Security.Claims;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Electoral;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Common;

/// <summary>
/// Sonda partilhada pelos handlers de teste — conta invocações para
/// provar que o CachingBehavior evitou a segunda execução.
/// </summary>
public sealed class PipelineProbe
{
    public int CountedQueryCalls;
}

// ===== Requests + handlers de teste (assembly de teste → MediatR via factory) =====

/// <summary>Comando que só Admin pode executar — prova AuthorizationBehavior.</summary>
public sealed record AdminPingCommand : BaseCommand<string>, IAuthorizedRequest
{
    public IReadOnlyCollection<string> RequiredRoles => ["Admin"];
}

public sealed class AdminPingCommandHandler : IRequestHandler<AdminPingCommand, string>
{
    public Task<string> Handle(AdminPingCommand request, CancellationToken cancellationToken)
        => Task.FromResult("admin-ok");
}

/// <summary>Query que exige apenas autenticação (RequiredRoles vazio).</summary>
public sealed record AuthenticatedPingQuery : BaseQuery<string>, IAuthorizedRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [];
}

public sealed class AuthenticatedPingQueryHandler : IRequestHandler<AuthenticatedPingQuery, string>
{
    public Task<string> Handle(AuthenticatedPingQuery request, CancellationToken cancellationToken)
        => Task.FromResult("auth-ok");
}

/// <summary>Query cacheável — conta chamadas para provar hit de cache.</summary>
public sealed record CountedQuery : BaseQuery<int>
{
    public override IReadOnlyCollection<string> CacheTags => ["pipeline-probe"];
}

public sealed class CountedQueryHandler(PipelineProbe probe)
    : IRequestHandler<CountedQuery, int>
{
    public Task<int> Handle(CountedQuery request, CancellationToken cancellationToken)
        => Task.FromResult(Interlocked.Increment(ref probe.CountedQueryCalls));
}

/// <summary>
/// Comando que adiciona uma Province SEM chamar SaveChanges — prova que o
/// TransactionBehavior faz o commit via IUnitOfWork depois do handler.
/// </summary>
public sealed record AddProbeProvinceCommand(string Name) : BaseCommand<string>;

public sealed class AddProbeProvinceCommandHandler(AeiDbContext db)
    : IRequestHandler<AddProbeProvinceCommand, string>
{
    public Task<string> Handle(AddProbeProvinceCommand request, CancellationToken cancellationToken)
    {
        db.Provinces.Add(new Province($"T-{request.Name}", request.Name));
        return Task.FromResult(request.Name); // sem SaveChanges — o commit é do behavior
    }
}

/// <summary>Comando auditável — prova que AuditResource chega ao AuditLog.</summary>
public sealed record AuditablePingCommand : BaseCommand<string>, IAuditableRequest
{
    public string AuditResource => "ProbeEntity";
}

public sealed class AuditablePingCommandHandler : IRequestHandler<AuditablePingCommand, string>
{
    public Task<string> Handle(AuditablePingCommand request, CancellationToken cancellationToken)
        => Task.FromResult("audited-ok");
}

/// <summary>Comando que falha — prova que não fica entrada de auditoria.</summary>
public sealed record FailingCommand : BaseCommand<string>;

public sealed class FailingCommandHandler : IRequestHandler<FailingCommand, string>
{
    public Task<string> Handle(FailingCommand request, CancellationToken cancellationToken)
        => throw new InvalidOperationException("falha deliberada");
}

// ===== Testes =====

[Collection("AeiApi")]
public class PipelineBehaviorsIntegrationTests(AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope()
    {
        var scope = factory.Services.CreateScope();
        return scope;
    }

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "test@aei.local"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    // --- AuthorizationBehavior ---

    [Fact]
    public async Task AnonymousAuthorizedCommand_ThrowsUnauthorized()
    {
        using var scope = NewScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => mediator.Send(new AdminPingCommand()));
    }

    [Fact]
    public async Task AnonymousNonAuthorizedQuery_Passes()
    {
        using var scope = NewScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var provinces = await mediator.Send(
            new AEI.Application.Electoral.Queries.GetProvincesQuery());
        Assert.NotNull(provinces);
    }

    [Fact]
    public async Task AdminRole_ExecutesAuthorizedCommand()
    {
        using var scope = NewScope();
        SetUser(scope.ServiceProvider, "Admin");
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new AdminPingCommand());
        Assert.Equal("admin-ok", result);
    }

    [Fact]
    public async Task ViewerRole_CannotExecuteAdminCommand()
    {
        using var scope = NewScope();
        SetUser(scope.ServiceProvider, "Viewer");
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => mediator.Send(new AdminPingCommand()));
    }

    [Fact]
    public async Task AuthenticatedWithoutRoles_PassesEmptyRequiredRoles()
    {
        using var scope = NewScope();
        SetUser(scope.ServiceProvider); // autenticado, sem roles
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new AuthenticatedPingQuery());
        Assert.Equal("auth-ok", result);
    }

    // --- CachingBehavior ---

    [Fact]
    public async Task CacheableQuery_SecondCallHitsCache()
    {
        var probe = factory.Services.GetRequiredService<PipelineProbe>();
        var before = probe.CountedQueryCalls;

        string? first;
        string? second;
        using (var scope1 = NewScope())
        {
            first = (await scope1.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new CountedQuery())).ToString();
        }
        using (var scope2 = NewScope())
        {
            second = (await scope2.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new CountedQuery())).ToString();
        }

        Assert.Equal(first, second);
        Assert.Equal(before + 1, probe.CountedQueryCalls); // handler correu UMA vez
    }

    // --- TransactionBehavior ---

    [Fact]
    public async Task Command_PersistsViaUnitOfWorkAfterHandler()
    {
        var name = $"Prov-{Guid.NewGuid():N}"[..12];
        using (var scope = NewScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new AddProbeProvinceCommand(name));
            Assert.Equal(name, result);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var saved = await db.Provinces.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Name == name);
        Assert.NotNull(saved);
    }

    // --- AuditBehavior ---

    [Fact]
    public async Task Command_WritesAuditEntry_WithActor_And_Resource()
    {
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new AuditablePingCommand());
            Assert.Equal("audited-ok", result);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var entry = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == nameof(AuditablePingCommand))
            .OrderByDescending(a => a.At)
            .FirstAsync();

        Assert.Equal("test@aei.local", entry.Actor);
        Assert.Equal("ProbeEntity", entry.EntityType); // AuditResource do IAuditableRequest
        Assert.Null(entry.BeforeJson); // só metadados — sem payload
        Assert.Null(entry.AfterJson);
    }

    [Fact]
    public async Task Command_WithoutAuditResource_UsesApplicationRequest()
    {
        using (var scope = NewScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new AddProbeProvinceCommand($"Audit-{Guid.NewGuid():N}"[..12]));
            Assert.NotNull(result);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var entry = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == nameof(AddProbeProvinceCommand))
            .OrderByDescending(a => a.At)
            .FirstAsync();

        Assert.Equal("ApplicationRequest", entry.EntityType);
        Assert.Equal("anonymous", entry.Actor); // sem HttpContext autenticado
    }

    [Fact]
    public async Task Query_DoesNotWriteAuditEntry()
    {
        var before = 0;
        using (var scope = NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
            before = await db.AuditLogs.CountAsync(
                a => a.Action == nameof(AEI.Application.Electoral.Queries.GetProvincesQuery));
        }

        using (var scope = NewScope())
        {
            await scope.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new AEI.Application.Electoral.Queries.GetProvincesQuery());
        }

        using var verify = NewScope();
        var dbVerify = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var after = await dbVerify.AuditLogs.CountAsync(
            a => a.Action == nameof(AEI.Application.Electoral.Queries.GetProvincesQuery));
        Assert.Equal(before, after); // queries não são auditadas
    }

    [Fact]
    public async Task FailedCommand_DoesNotWriteAuditEntry()
    {
        using (var scope = NewScope())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                scope.ServiceProvider.GetRequiredService<IMediator>()
                    .Send(new FailingCommand()));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var count = await db.AuditLogs.CountAsync(
            a => a.Action == nameof(FailingCommand));
        Assert.Equal(0, count);
    }
}
