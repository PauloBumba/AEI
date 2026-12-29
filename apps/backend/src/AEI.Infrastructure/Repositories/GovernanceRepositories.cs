using AEI.Application.Governance.Ports;
using AEI.Domain.Governance;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public class AuditLogRepository(DbContext dbContext) : IAuditLogRepository
{
    public async Task<IReadOnlyList<AuditLog>> GetEntriesAsync(
        string? entityType = null,
        int? entityId = null,
        string? action = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<AuditLog>().AsNoTracking().AsQueryable();

        if (entityType is not null)
            query = query.Where(e => e.EntityType == entityType);
        if (entityId is not null)
            query = query.Where(e => e.EntityId == entityId);
        if (action is not null)
            query = query.Where(e => e.Action == action);

        return await query
            .OrderByDescending(e => e.At)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}

public class PublicationStatusRepository(DbContext dbContext) : IPublicationStatusRepository
{
    public async Task<IReadOnlyList<PublicationStatusRecord>> GetStatusesAsync(
        string? entityType = null,
        string? status = null,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<PublicationStatusRecord>().AsNoTracking().AsQueryable();

        if (entityType is not null)
            query = query.Where(s => s.EntityType == entityType);
        if (status is not null)
            query = query.Where(s => s.Status == status);

        return await query
            .OrderByDescending(s => s.ChangedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<PublicationStatusRecord?> GetLatestStatusAsync(
        string entityType, int entityId, CancellationToken cancellationToken = default)
        => dbContext.Set<PublicationStatusRecord>().AsNoTracking()
            .Where(s => s.EntityType == entityType && s.EntityId == entityId)
            .OrderByDescending(s => s.ChangedAt)
            .ThenByDescending(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(PublicationStatusRecord record)
        => dbContext.Set<PublicationStatusRecord>().Add(record);
}

public class RoleRepository(DbContext dbContext) : IRoleRepository
{
    public async Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default)
        => await dbContext.Set<Role>()
            .AsNoTracking()
            .Include(r => r.Permissions)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);
}
