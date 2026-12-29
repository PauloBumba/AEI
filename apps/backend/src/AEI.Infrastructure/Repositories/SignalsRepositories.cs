using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public class SocialPlatformRepository(DbContext dbContext) : ISocialPlatformRepository
{
    public async Task<IReadOnlyList<SocialPlatform>> GetAllAsync(CancellationToken cancellationToken = default)
        => await dbContext.Set<SocialPlatform>().AsNoTracking().ToListAsync(cancellationToken);
}

public class MonitorTargetRepository(DbContext dbContext) : IMonitorTargetRepository
{
    public async Task<IReadOnlyList<MonitorTarget>> GetTargetsAsync(
        int? platformId = null,
        string? kind = null,
        bool? active = null,
        int take = 200,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<MonitorTarget>()
            .AsNoTracking()
            .Include(t => t.Platform)
            .AsQueryable();

        if (platformId is not null)
            query = query.Where(t => t.PlatformId == platformId);
        if (kind is not null)
            query = query.Where(t => t.Kind == kind);
        if (active is not null)
            query = query.Where(t => t.Active == active);

        return await query
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<MonitorTarget?> FindByIdAsync(
        int id, CancellationToken cancellationToken = default)
        => dbContext.Set<MonitorTarget>()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(
        int platformId, string kind, string reference,
        CancellationToken cancellationToken = default)
        => dbContext.Set<MonitorTarget>().AsNoTracking().AnyAsync(
            t => t.PlatformId == platformId
                && t.Kind == kind
                && t.Reference == reference,
            cancellationToken);

    public void Add(MonitorTarget target) => dbContext.Set<MonitorTarget>().Add(target);
}

public class CollectionRunRepository(DbContext dbContext) : ICollectionRunRepository
{
    public Task<CollectionRun?> FindByIdAsync(
        int id, CancellationToken cancellationToken = default)
        => dbContext.Set<CollectionRun>()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public void Add(CollectionRun run) => dbContext.Set<CollectionRun>().Add(run);
}

public class AttentionMetricRepository(DbContext dbContext) : IAttentionMetricRepository
{
    public async Task<IReadOnlyList<AttentionMetric>> GetMetricsAsync(
        DateTime? windowStart = null,
        string? scope = null,
        string? provinceCode = null,
        string? entityType = null,
        string? entityReference = null,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<AttentionMetric>().AsNoTracking().AsQueryable();

        if (windowStart is not null)
            query = query.Where(m => m.WindowStart >= windowStart);
        if (scope is not null)
            query = query.Where(m => m.Scope == scope);
        if (provinceCode is not null)
            query = query.Where(m => m.ProvinceCode == provinceCode);
        if (entityType is not null)
            query = query.Where(m => m.EntityType == entityType);
        if (entityReference is not null)
            query = query.Where(m => m.EntityReference == entityReference);

        return await query
            .OrderByDescending(m => m.TotalEngagement)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}

public class SocialPublicationRepository(DbContext dbContext) : ISocialPublicationRepository
{
    public async Task<IReadOnlyList<SocialPublication>> GetPublicationsAsync(
        int? platformId = null,
        string? entityType = null,
        string? entityReference = null,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<SocialPublication>()
            .AsNoTracking()
            .Include(p => p.Platform)
            .Include(p => p.EntityLinks)
            .Include(p => p.Analyses)
            .AsQueryable();

        if (platformId is not null)
            query = query.Where(p => p.PlatformId == platformId);

        if (entityType is not null || entityReference is not null)
        {
            query = query.Where(p => p.EntityLinks.Any(l =>
                (entityType == null || l.EntityType == entityType) &&
                (entityReference == null || l.EntityReference == entityReference)));
        }

        return await query
            .OrderByDescending(p => p.PublishedAt ?? p.CollectedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}

public class PipelineStatusRepository(DbContext dbContext) : IPipelineStatusRepository
{
    public async Task<PipelineStatusSnapshot> GetStatusAsync(
        int recentRuns = 10, CancellationToken cancellationToken = default)
    {
        var publications = await dbContext.Set<SocialPublication>().CountAsync(cancellationToken);
        var analyses = await dbContext.Set<ContentAnalysis>().CountAsync(cancellationToken);
        var links = await dbContext.Set<PublicationEntityLink>().CountAsync(cancellationToken);

        var runs = await dbContext.Set<CollectionRun>()
            .AsNoTracking()
            .Include(r => r.Platform)
            .OrderByDescending(r => r.StartedAt)
            .Take(recentRuns)
            .ToListAsync(cancellationToken);

        return new PipelineStatusSnapshot(publications, analyses, links, runs);
    }
}
