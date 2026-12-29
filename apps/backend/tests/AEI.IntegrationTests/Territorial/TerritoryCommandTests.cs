using System.Security.Claims;
using AEI.Application.Territorial.Commands;
using AEI.Domain.Territorial;
using AEI.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AEI.IntegrationTests.Territorial;

/// <summary>
/// RegisterGeographicUnitCommand + RegisterTerritoryVersionCommand +
/// CloseTerritoryVersionCommand + RegisterTerritorialMappingCommand —
/// catálogo territorial versionado (Admin|Operator, auditado).
/// Pipeline completo via factory partilhada.
/// </summary>
[Collection("AeiApi")]
public class TerritoryCommandTests(Common.AeiWebApplicationFactory factory)
{
    private IServiceScope NewScope() => factory.Services.CreateScope();

    private static void SetUser(IServiceProvider services, params string[] roles)
    {
        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "geo@aei.test"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")),
        };
    }

    private static string Suffix() => Guid.NewGuid().ToString("N")[..8];

    [Fact]
    public async Task Admin_Registers_Unit_Version_Close_And_Mapping()
    {
        var suffix = Suffix();
        var provCode = $"PR-{suffix}";
        var munCode = $"MU-{suffix}";

        int unitId;
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var province = await mediator.Send(new RegisterGeographicUnitCommand(
                provCode, $"Província {suffix}", "PROVINCE"));
            Assert.True(province.Id > 0);
            Assert.Equal("province", province.Level);

            var municipality = await mediator.Send(new RegisterGeographicUnitCommand(
                munCode, $"Município {suffix}", "municipality", province.Id));
            unitId = municipality.Id;
            Assert.Equal(province.Id, municipality.ParentId);

            // Vigência aberta.
            var v1 = await mediator.Send(new RegisterTerritoryVersionCommand(
                unitId, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                SourceReference: "Decreto 01/2020"));
            Assert.True(v1.Id > 0);
            Assert.Null(v1.ValidTo);

            // Sobreposição → 409.
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new RegisterTerritoryVersionCommand(
                    unitId, new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc))));

            // Fecha e abre a sucessora — fluxo correcto de versionamento.
            await mediator.Send(new CloseTerritoryVersionCommand(
                unitId, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            var v2 = await mediator.Send(new RegisterTerritoryVersionCommand(
                unitId, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                SourceReference: "Decreto 02/2025"));
            Assert.True(v2.Id > 0);

            var mapping = await mediator.Send(new RegisterTerritorialMappingCommand(
                munCode, $"NEW-{munCode}", "SPLIT",
                new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.Equal("split", mapping.MappingType);
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var versions = await db.TerritoryVersions.AsNoTracking()
            .Where(v => v.UnitId == unitId)
            .OrderBy(v => v.ValidFrom)
            .ToListAsync();
        Assert.Equal(2, versions.Count);
        Assert.Equal(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            versions[0].ValidTo);
        Assert.Null(versions[1].ValidTo);
    }

    [Fact]
    public async Task Validation_Errors_Are_Enforced()
    {
        var suffix = Suffix();

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Operator");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var province = await mediator.Send(new RegisterGeographicUnitCommand(
                $"PR-{suffix}", "Província", "province"));

            // Código duplicado (CI) → 409; level inválido → 400.
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new RegisterGeographicUnitCommand(
                    $"pr-{suffix.ToUpperInvariant()}", "Dup", "province")));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterGeographicUnitCommand(
                    $"XX-{suffix}", "X", "district")));

            // Pai tem de estar acima: município como pai de comuna é OK,
            // província como pai de município também; mas município
            // como pai de outro município → 400 (mesmo nível).
            var mun = await mediator.Send(new RegisterGeographicUnitCommand(
                $"MU-{suffix}", "Município", "municipality", province.Id));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterGeographicUnitCommand(
                    $"MU2-{suffix}", "Município 2", "municipality", mun.Id)));

            // Versão: unidade inexistente → 404; validTo <= validFrom → 400.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new RegisterTerritoryVersionCommand(
                    999999, DateTime.UtcNow)));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterTerritoryVersionCommand(
                    mun.Id, new DateTime(2020, 1, 1),
                    new DateTime(2019, 1, 1))));

            // Close: unidade inexistente → 404; sem vigência aberta → 409.
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                mediator.Send(new CloseTerritoryVersionCommand(
                    999999, DateTime.UtcNow)));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                mediator.Send(new CloseTerritoryVersionCommand(
                    mun.Id, DateTime.UtcNow)));

            // Mapping: tipo inválido / from==to → 400.
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterTerritorialMappingCommand(
                    "A", "B", "fusion", DateTime.UtcNow)));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                mediator.Send(new RegisterTerritorialMappingCommand(
                    "A", "a", "rename", DateTime.UtcNow)));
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
                mediator.Send(new RegisterGeographicUnitCommand(
                    $"AN-{Suffix()}", "Anon", "province")));
        }
        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Viewer");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new RegisterTerritorialMappingCommand(
                    "A", "B", "rename", DateTime.UtcNow)));
        }
    }

    [Fact]
    public async Task Writes_Are_Audited()
    {
        var suffix = Suffix();

        using (var scope = NewScope())
        {
            SetUser(scope.ServiceProvider, "Admin");
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new RegisterGeographicUnitCommand(
                $"AU-{suffix}", "Audit Unit", "locality"));
        }

        using var verify = NewScope();
        var db = verify.ServiceProvider.GetRequiredService<AeiDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Action == "RegisterGeographicUnitCommand"
                && a.EntityType == "GeographicUnit")
            .OrderByDescending(a => a.At)
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Equal("geo@aei.test", audit.Actor);
    }
}
