using AEI.Application.Knowledge.Ports;
using AEI.Application.Messaging.Contracts;
using AEI.Domain.Knowledge;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public sealed class EmbedIndexStore(AeiDbContext db) : IEmbedIndexStore
{
    public async Task<string?> LoadOwnerTextAsync(
        string ownerType, int ownerId, CancellationToken cancellationToken = default)
    {
        return ownerType switch
        {
            EmbedIndexTask.Document => await db.Documents.AsNoTracking()
                .Where(d => d.Id == ownerId)
                .Select(d => d.Title + " — " + (d.Description ?? ""))
                .FirstOrDefaultAsync(cancellationToken),
            EmbedIndexTask.Publication => await db.SocialPublications.AsNoTracking()
                .Where(p => p.Id == ownerId)
                .Select(p => p.TextContent ?? p.Description)
                .FirstOrDefaultAsync(cancellationToken),
            _ => null,
        };
    }

    public async Task<bool> HasEmbeddingAsync(
        string ownerType, int ownerId, CancellationToken cancellationToken = default)
        => await db.TextEmbeddings.AsNoTracking().AnyAsync(
            e => e.OwnerType == ownerType && e.OwnerId == ownerId,
            cancellationToken);

    public void AddEmbedding(TextEmbedding embedding)
        => db.TextEmbeddings.Add(embedding);

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
