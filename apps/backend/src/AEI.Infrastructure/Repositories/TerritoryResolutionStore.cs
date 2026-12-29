using AEI.Application.Signals.Ports;
using AEI.Domain.Signals;
using AEI.Domain.Territorial;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public sealed class TerritoryResolutionStore(AeiDbContext db) : ITerritoryResolutionStore
{
    public async Task<SocialPublication?> GetPublicationAsync(
        int id, CancellationToken cancellationToken = default)
        => await db.SocialPublications.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<GeographicUnit?> FindProvinceAsync(
        string guess, CancellationToken cancellationToken = default)
    {
        var normalized = guess.Trim();
        return await db.GeographicUnits.AsNoTracking()
            .Where(u => u.Level == "province"
                && (u.Code.ToLower() == normalized.ToLower()
                    || u.Name.ToLower() == normalized.ToLower()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> HasLinkAsync(
        int publicationId, string provinceCode, CancellationToken cancellationToken = default)
        => await db.MentionTerritoryLinks.AsNoTracking().AnyAsync(
            l => l.PublicationId == publicationId && l.ProvinceCode == provinceCode,
            cancellationToken);

    public void AddLink(MentionTerritoryLink link)
        => db.MentionTerritoryLinks.Add(link);

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
