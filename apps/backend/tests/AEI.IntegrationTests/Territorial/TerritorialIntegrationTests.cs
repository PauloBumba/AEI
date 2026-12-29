using AEI.Application.Common;
using AEI.Application.Territorial.Ports;
using AEI.Application.Territorial.Queries;
using AEI.Domain.Territorial;
using AEI.Infrastructure.Persistence;
using AEI.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AEI.IntegrationTests.Territorial;

/// <summary>
/// Bounded context Territorial — queries CQRS de unidades geográficas,
/// vigências e correspondências contra PostgreSQL real (schema legado
/// PascalCase). Valida hierarquia, geografia-da-época (validAt) e o
/// vazio honesto.
/// </summary>
public sealed class TerritorialIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AeiDbContext>(options =>
            options.UseNpgsql(_postgres.GetConnectionString()));
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<AeiDbContext>());
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
            typeof(AeiRoles).Assembly,
            typeof(AEI.Infrastructure.Services.DependencyInjection).Assembly));
        services.AddScoped<IGeographicUnitRepository, GeographicUnitRepository>();
        services.AddScoped<ITerritoryVersionRepository, TerritoryVersionRepository>();
        services.AddScoped<ITerritorialMappingRepository, TerritorialMappingRepository>();

        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        await db.Database.EnsureCreatedAsync();
        await SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private static async Task SeedAsync(AeiDbContext db)
    {
        var luanda = new GeographicUnit("LUA", "Luanda", "province");
        var benguela = new GeographicUnit("BGO", "Benguela", "province");
        db.GeographicUnits.AddRange(luanda, benguela);
        await db.SaveChangesAsync();

        var samba = new GeographicUnit("LUA-SAM", "Samba", "municipality", luanda.Id);
        var belas = new GeographicUnit("LUA-BEL", "Belas", "municipality", luanda.Id);
        db.GeographicUnits.AddRange(samba, belas);
        await db.SaveChangesAsync();

        db.TerritoryVersions.AddRange(
            // Luanda: divisão antiga (2010-2020) e actual (2020-)
            new TerritoryVersion(luanda.Id, Utc(2010, 1, 1),
                Utc(2020, 1, 1), sourceReference: "INE 2010"),
            new TerritoryVersion(luanda.Id, Utc(2020, 1, 1),
                geometryReference: "SRID=4326;POLYGON(...)", sourceReference: "INE 2020"),
            // Benguela: só vigência actual
            new TerritoryVersion(benguela.Id, Utc(2021, 6, 1),
                sourceReference: "CNE"));

        db.TerritorialMappings.AddRange(
            new TerritorialMapping("LUA-OLD", "LUA", "admin_change",
                Utc(2020, 1, 1), sourceReference: "Decreto 1/2020"),
            new TerritorialMapping("BGO-N", "BGO-S", "split",
                Utc(2021, 6, 1)));

        await db.SaveChangesAsync();
    }

    private static DateTime Utc(int y, int m, int d) => new(y, m, d, 0, 0, 0, DateTimeKind.Utc);

    private ISender Sender => _services.GetRequiredService<ISender>();

    [Fact]
    public async Task Units_FilterByLevel_AndByParent()
    {
        var provinces = await Sender.Send(new GetGeographicUnitsQuery(Level: "province"));
        Assert.Equal(2, provinces.Count);
        Assert.Equal("Benguela", provinces[0].Name); // ordenado por nome
        Assert.Equal("Luanda", provinces[1].Name);

        var allMun = await Sender.Send(new GetGeographicUnitsQuery(Level: "municipality"));
        Assert.Equal(2, allMun.Count);
        Assert.All(allMun, m => Assert.Equal("Luanda", m.ParentName));
        Assert.All(allMun, m => Assert.Equal(0, m.ChildrenCount));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var luandaId = await db.GeographicUnits
            .Where(u => u.Code == "LUA").Select(u => u.Id).SingleAsync();
        var byParent = await Sender.Send(
            new GetGeographicUnitsQuery(ParentId: luandaId));
        Assert.Equal(2, byParent.Count);
        Assert.All(byParent, m => Assert.Equal(luandaId, m.ParentId));
    }

    [Fact]
    public async Task Versions_ValidAt_ReturnsOnlyVersionsOfThatDate()
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AeiDbContext>();
        var luandaId = await db.GeographicUnits
            .Where(u => u.Code == "LUA").Select(u => u.Id).SingleAsync();

        var in2015 = await Sender.Send(new GetTerritoryVersionsQuery(
            UnitId: luandaId, ValidAt: Utc(2015, 6, 1)));
        var single2015 = Assert.Single(in2015);
        Assert.Equal(Utc(2010, 1, 1), single2015.ValidFrom);
        Assert.False(single2015.IsCurrent);

        var in2024 = await Sender.Send(new GetTerritoryVersionsQuery(
            UnitId: luandaId, ValidAt: Utc(2024, 6, 1)));
        var single2024 = Assert.Single(in2024);
        Assert.Equal(Utc(2020, 1, 1), single2024.ValidFrom);
        Assert.True(single2024.IsCurrent); // sem ValidTo = vigente
        Assert.Equal("LUA", single2024.UnitCode);
    }

    [Fact]
    public async Task Versions_NoFilter_ReturnsAllDesc_WithUnitResolved()
    {
        var all = await Sender.Send(new GetTerritoryVersionsQuery());
        Assert.Equal(3, all.Count);
        Assert.All(all, v => Assert.NotNull(v.UnitName));
    }

    [Fact]
    public async Task Mappings_FilterByFromCode_AndToCode()
    {
        var all = await Sender.Send(new GetTerritorialMappingsQuery());
        Assert.Equal(2, all.Count);
        Assert.Equal("split", all[0].MappingType); // EffectiveFrom desc: 2021 > 2020

        var byFrom = await Sender.Send(new GetTerritorialMappingsQuery(FromCode: "LUA-OLD"));
        var single = Assert.Single(byFrom);
        Assert.Equal("LUA", single.ToCode);
        Assert.Equal("Decreto 1/2020", single.SourceReference);

        var byTo = await Sender.Send(new GetTerritorialMappingsQuery(ToCode: "BGO-S"));
        Assert.Single(byTo);
        Assert.Equal("split", byTo[0].MappingType);
    }

    [Fact]
    public async Task Units_UnknownLevel_ReturnsEmpty()
    {
        var result = await Sender.Send(new GetGeographicUnitsQuery(Level: "planet"));
        Assert.Empty(result); // vazio honesto
    }
}
