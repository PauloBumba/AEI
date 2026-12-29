using AEI.Application.Signals.Ports;
using AEI.Domain.Knowledge;
using AEI.Domain.Signals;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public sealed class PublicationValidationStore(AeiDbContext db) : IPublicationValidationStore
{
    public async Task<SocialPublication?> GetPublicationAsync(
        int id, CancellationToken cancellationToken = default)
        => await db.SocialPublications.AsNoTracking()
            .Include(p => p.Platform)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<bool> HasValidationAsync(
        int publicationId, CancellationToken cancellationToken = default)
        => await db.Set<ValidationRecord>().AsNoTracking().AnyAsync(
            v => v.EntityType == "publication" && v.EntityId == publicationId,
            cancellationToken);

    public void AddValidation(ValidationRecord record)
        => db.Set<ValidationRecord>().Add(record);

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
