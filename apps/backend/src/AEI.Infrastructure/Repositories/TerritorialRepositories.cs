using AEI.Application.Territorial.Ports;
using AEI.Domain.Territorial;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public class GeographicUnitRepository(DbContext dbContext) : IGeographicUnitRepository
{
    public async Task<IReadOnlyList<GeographicUnit>> GetUnitsAsync(
        string? level = null,
        int? parentId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<GeographicUnit>()
            .AsNoTracking()
            .Include(u => u.Parent)
            .Include(u => u.Children)
            .AsQueryable();

        if (level is not null)
            query = query.Where(u => u.Level == level);
        if (parentId is not null)
            query = query.Where(u => u.ParentId == parentId);

        return await query
            .OrderBy(u => u.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<GeographicUnit?> GetUnitAsync(int id, CancellationToken cancellationToken = default)
        => await dbContext.Set<GeographicUnit>()
            .AsNoTracking()
            .Include(u => u.Parent)
            .Include(u => u.Children)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
        => dbContext.Set<GeographicUnit>().AsNoTracking().AnyAsync(
            u => u.Code.ToLower() == code.ToLower(), cancellationToken);

    public void Add(GeographicUnit unit) => dbContext.Set<GeographicUnit>().Add(unit);
}

public class TerritoryVersionRepository(DbContext dbContext) : ITerritoryVersionRepository
{
    public async Task<IReadOnlyList<TerritoryVersion>> GetVersionsAsync(
        int? unitId = null,
        DateTime? validAt = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<TerritoryVersion>()
            .AsNoTracking()
            .Include(v => v.Unit)
            .AsQueryable();

        if (unitId is not null)
            query = query.Where(v => v.UnitId == unitId);
        if (validAt is not null)
        {
            var at = validAt.Value;
            query = query.Where(v => v.ValidFrom <= at && (v.ValidTo == null || at < v.ValidTo));
        }

        return await query
            .OrderByDescending(v => v.ValidFrom)
            .ToListAsync(cancellationToken);
    }

    public Task<TerritoryVersion?> FindOpenVersionAsync(
        int unitId, CancellationToken cancellationToken = default)
        => dbContext.Set<TerritoryVersion>()
            .FirstOrDefaultAsync(v => v.UnitId == unitId && v.ValidTo == null,
                cancellationToken);

    public void Add(TerritoryVersion version)
        => dbContext.Set<TerritoryVersion>().Add(version);
}

public class TerritorialMappingRepository(DbContext dbContext) : ITerritorialMappingRepository
{
    public async Task<IReadOnlyList<TerritorialMapping>> GetMappingsAsync(
        string? fromCode = null,
        string? toCode = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<TerritorialMapping>().AsNoTracking().AsQueryable();

        if (fromCode is not null)
            query = query.Where(m => m.FromCode == fromCode);
        if (toCode is not null)
            query = query.Where(m => m.ToCode == toCode);

        return await query
            .OrderByDescending(m => m.EffectiveFrom)
            .ToListAsync(cancellationToken);
    }

    public void Add(TerritorialMapping mapping)
        => dbContext.Set<TerritorialMapping>().Add(mapping);
}
