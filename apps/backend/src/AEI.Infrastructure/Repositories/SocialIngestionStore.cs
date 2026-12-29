using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

/// <summary>
/// Escrita do pipeline de ingestão social sobre AeiDbContext —
/// resolve a plataforma por código, verifica dedup de negócio
/// (ContentHash ou plataforma+external_id) e grava append-only.
/// </summary>
public sealed class SocialIngestionStore(AeiDbContext db) : ISocialIngestionStore
{
    public async Task<SocialPlatform?> FindPlatformByCodeAsync(
        string code, CancellationToken cancellationToken = default)
        => await db.SocialPlatforms.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == code, cancellationToken);

    public async Task<SocialPublication?> FindPublicationAsync(
        int platformId, string externalContentId, string? contentHash,
        CancellationToken cancellationToken = default)
        => await db.SocialPublications.AsNoTracking().FirstOrDefaultAsync(p =>
            (contentHash != null && p.ContentHash == contentHash) ||
            (p.PlatformId == platformId && p.ExternalContentId == externalContentId),
            cancellationToken);

    public void AddPublication(SocialPublication publication)
        => db.SocialPublications.Add(publication);

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
