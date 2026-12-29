using AEI.Application.Common.Interfaces;
using AEI.Domain.Entities;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public class OutboxRepository(DbContext dbContext) : IOutboxRepository
{
    public async Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
        => await dbContext.Set<OutboxMessage>().AddAsync(message, cancellationToken);

    public async Task<List<OutboxMessage>> GetPendingMessagesAsync(int batchSize, CancellationToken cancellationToken = default)
        => await dbContext.Set<OutboxMessage>()
            .Where(m => m.ProcessedAt == null && m.RetryCount < m.MaxRetries)
            .OrderBy(m => m.OccurredAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    public async Task MarkAsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var message = await dbContext.Set<OutboxMessage>().FindAsync([messageId], cancellationToken);
        message?.MarkProcessed();
    }

    public async Task MarkAsFailedAsync(Guid messageId, string error, CancellationToken cancellationToken = default)
    {
        var message = await dbContext.Set<OutboxMessage>().FindAsync([messageId], cancellationToken);
        message?.MarkFailed(error);
    }

    public async Task<bool> IsProcessedAsync(Guid eventId, string consumer, CancellationToken cancellationToken = default)
        => await dbContext.Set<ProcessedMessage>()
            .AnyAsync(p => p.EventId == eventId && p.Consumer == consumer, cancellationToken);
}
