using AEI.Application.Common.Interfaces;
using AEI.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public sealed class InboxStore(DbContext dbContext) : IInboxStore
{
    public async Task<bool> TryMarkProcessedAsync(
        Guid eventId,
        string consumer,
        CancellationToken cancellationToken = default)
    {
        if (eventId == Guid.Empty) throw new ArgumentException("Event id is required.", nameof(eventId));
        if (string.IsNullOrWhiteSpace(consumer)) throw new ArgumentException("Consumer is required.", nameof(consumer));

        var alreadyProcessed = await dbContext.Set<ProcessedMessage>()
            .AnyAsync(message => message.EventId == eventId && message.Consumer == consumer, cancellationToken);
        if (alreadyProcessed)
            return false;

        dbContext.Set<ProcessedMessage>().Add(new ProcessedMessage(eventId, consumer.Trim()));
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            dbContext.ChangeTracker.Clear();
            return await dbContext.Set<ProcessedMessage>()
                .AnyAsync(message => message.EventId == eventId && message.Consumer == consumer, cancellationToken);
        }
    }

    public async Task ReleaseAsync(
        Guid eventId,
        string consumer,
        CancellationToken cancellationToken = default)
    {
        var processed = await dbContext.Set<ProcessedMessage>()
            .FirstOrDefaultAsync(m => m.EventId == eventId && m.Consumer == consumer, cancellationToken);
        if (processed == null) return;

        dbContext.Set<ProcessedMessage>().Remove(processed);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
