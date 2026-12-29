using AEI.Application.Territorial.Ports;
using AEI.BuildingBlocks.Application;
using MediatR;

namespace AEI.Application.Territorial.Queries;

// ===== DTOs =====

public sealed record GeographicUnitDto(
    int Id, string Code, string Name, string Level,
    int? ParentId, string? ParentName, int ChildrenCount);

public sealed record TerritoryVersionDto(
    int Id, int UnitId, string? UnitCode, string? UnitName, string? UnitLevel,
    DateTime ValidFrom, DateTime? ValidTo, bool IsCurrent,
    string? GeometryReference, string? SourceReference);

public sealed record TerritorialMappingDto(
    int Id, string FromCode, string ToCode, string MappingType,
    DateTime EffectiveFrom, string? SourceReference);

// ===== Queries =====

/// <summary>
/// Unidades geográficas por nível (province|municipality|commune|city|
/// locality) e/ou pai. Ordenadas por nome.
/// </summary>
public sealed record GetGeographicUnitsQuery(
    string? Level = null, int? ParentId = null)
    : BaseQuery<IReadOnlyList<GeographicUnitDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["territory"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(30);
}

/// <summary>
/// Vigências territoriais — unitId filtra por unidade; validAt devolve
/// apenas as vigências válidas nessa data (geografia da época,
/// DOMAIN_MODEL.md §8). IsCurrent marca as sem ValidTo.
/// </summary>
public sealed record GetTerritoryVersionsQuery(
    int? UnitId = null, DateTime? ValidAt = null)
    : BaseQuery<IReadOnlyList<TerritoryVersionDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["territory"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(15);
}

/// <summary>Correspondências históricas entre códigos territoriais.</summary>
public sealed record GetTerritorialMappingsQuery(
    string? FromCode = null, string? ToCode = null)
    : BaseQuery<IReadOnlyList<TerritorialMappingDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["territory"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(30);
}

// ===== Handlers =====

public sealed class GetGeographicUnitsQueryHandler(IGeographicUnitRepository repo)
    : IRequestHandler<GetGeographicUnitsQuery, IReadOnlyList<GeographicUnitDto>>
{
    public async Task<IReadOnlyList<GeographicUnitDto>> Handle(
        GetGeographicUnitsQuery request, CancellationToken cancellationToken)
    {
        var units = await repo.GetUnitsAsync(
            request.Level, request.ParentId, cancellationToken);

        return units.Select(u => new GeographicUnitDto(
            u.Id, u.Code, u.Name, u.Level, u.ParentId,
            u.Parent?.Name, u.Children.Count)).ToList();
    }
}

public sealed class GetTerritoryVersionsQueryHandler(ITerritoryVersionRepository repo)
    : IRequestHandler<GetTerritoryVersionsQuery, IReadOnlyList<TerritoryVersionDto>>
{
    public async Task<IReadOnlyList<TerritoryVersionDto>> Handle(
        GetTerritoryVersionsQuery request, CancellationToken cancellationToken)
    {
        var versions = await repo.GetVersionsAsync(
            request.UnitId, request.ValidAt, cancellationToken);

        return versions.Select(v => new TerritoryVersionDto(
            v.Id, v.UnitId, v.Unit?.Code, v.Unit?.Name, v.Unit?.Level,
            v.ValidFrom, v.ValidTo, v.ValidTo is null,
            v.GeometryReference, v.SourceReference)).ToList();
    }
}

public sealed class GetTerritorialMappingsQueryHandler(ITerritorialMappingRepository repo)
    : IRequestHandler<GetTerritorialMappingsQuery, IReadOnlyList<TerritorialMappingDto>>
{
    public async Task<IReadOnlyList<TerritorialMappingDto>> Handle(
        GetTerritorialMappingsQuery request, CancellationToken cancellationToken)
    {
        var mappings = await repo.GetMappingsAsync(
            request.FromCode, request.ToCode, cancellationToken);

        return mappings.Select(m => new TerritorialMappingDto(
            m.Id, m.FromCode, m.ToCode, m.MappingType,
            m.EffectiveFrom, m.SourceReference)).ToList();
    }
}
