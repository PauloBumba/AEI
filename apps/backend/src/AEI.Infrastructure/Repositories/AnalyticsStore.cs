using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public sealed class AnalyticsStore(AeiDbContext db) : IAnalyticsStore
{
    public async Task<List<AttentionPublicationRow>> GetPublicationsAsync(
        DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default)
        => await db.SocialPublications.AsNoTracking()
            .Where(p => (p.PublishedAt ?? p.CollectedAt) >= windowStart
                && (p.PublishedAt ?? p.CollectedAt) < windowEnd)
            .Select(p => new AttentionPublicationRow(
                p.Id,
                (p.Likes ?? 0) + (p.Shares ?? 0) + (p.Views ?? 0) + (p.Comments ?? 0)))
            .ToListAsync(cancellationToken);

    public async Task<List<AttentionTerritoryRow>> GetTerritoryLinksAsync(
        IReadOnlyCollection<int> publicationIds, CancellationToken cancellationToken = default)
        => await db.MentionTerritoryLinks.AsNoTracking()
            .Where(l => l.PublicationId != null && l.ProvinceCode != null
                && publicationIds.Contains(l.PublicationId.Value))
            .Select(l => new AttentionTerritoryRow(
                l.PublicationId!.Value, l.ProvinceCode!))
            .ToListAsync(cancellationToken);

    public async Task<List<AttentionEntityRow>> GetEntityLinksAsync(
        IReadOnlyCollection<int> publicationIds, CancellationToken cancellationToken = default)
        => await db.PublicationEntityLinks.AsNoTracking()
            .Where(l => publicationIds.Contains(l.PublicationId))
            .Select(l => new AttentionEntityRow(
                l.PublicationId, l.EntityType, l.EntityReference))
            .ToListAsync(cancellationToken);

    public Task<int> DeleteMetricsAsync(
        DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default)
        => db.AttentionMetrics
            .Where(m => m.WindowStart == windowStart && m.WindowEnd == windowEnd)
            .ExecuteDeleteAsync(cancellationToken);

    public void AddMetrics(IEnumerable<AttentionMetric> metrics)
        => db.AttentionMetrics.AddRange(metrics);

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
