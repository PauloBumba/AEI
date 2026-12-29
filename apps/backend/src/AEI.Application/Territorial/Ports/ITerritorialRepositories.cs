using AEI.Domain.Territorial;

namespace AEI.Application.Territorial.Ports;

public interface IGeographicUnitRepository
{
    Task<IReadOnlyList<GeographicUnit>> GetUnitsAsync(
        string? level = null,
        int? parentId = null,
        CancellationToken cancellationToken = default);

    Task<GeographicUnit?> GetUnitAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Código já registado? (case-insensitive)</summary>
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);

    void Add(GeographicUnit unit);
}

public interface ITerritoryVersionRepository
{
    /// <summary>Vigências de uma unidade (ou todas), por início de vigência.</summary>
    Task<IReadOnlyList<TerritoryVersion>> GetVersionsAsync(
        int? unitId = null,
        DateTime? validAt = null,
        CancellationToken cancellationToken = default);

    /// <summary>Vigência aberta (ValidTo nula) da unidade — tracked.</summary>
    Task<TerritoryVersion?> FindOpenVersionAsync(
        int unitId, CancellationToken cancellationToken = default);

    void Add(TerritoryVersion version);
}

public interface ITerritorialMappingRepository
{
    Task<IReadOnlyList<TerritorialMapping>> GetMappingsAsync(
        string? fromCode = null,
        string? toCode = null,
        CancellationToken cancellationToken = default);

    void Add(TerritorialMapping mapping);
}
