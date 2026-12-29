using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public sealed class NlpAnalysisStore(AeiDbContext db) : INlpAnalysisStore
{
    public async Task<SocialPublication?> GetPublicationAsync(
        int id, CancellationToken cancellationToken = default)
        => await db.SocialPublications.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<bool> HasAnalysisAsync(
        int publicationId, string analysisType, CancellationToken cancellationToken = default)
        => await db.ContentAnalyses.AsNoTracking().AnyAsync(
            a => a.PublicationId == publicationId && a.AnalysisType == analysisType,
            cancellationToken);

    public async Task<bool> HasEntityLinkAsync(
        int publicationId, string entityType, string entityReference,
        CancellationToken cancellationToken = default)
        => await db.PublicationEntityLinks.AsNoTracking().AnyAsync(
            l => l.PublicationId == publicationId
                && l.EntityType == entityType
                && l.EntityReference == entityReference,
            cancellationToken);

    public void AddAnalysis(ContentAnalysis analysis)
        => db.ContentAnalyses.Add(analysis);

    public void AddEntityLink(PublicationEntityLink link)
        => db.PublicationEntityLinks.Add(link);

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
