using AEI.Domain.Common.Entities;
using AEI.Domain.Common.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Persistence;

public static class MediatorExtension
{
    /// <summary>
    /// Despacha os domain events dos AggregateRoots pendentes no ChangeTracker
    /// via MediatR — o OutboxDispatchHandler transforma-os em OutboxMessage
    /// dentro da mesma transação do SaveChanges.
    /// </summary>
    public static async Task DispatchDomainEventsAsync(this IMediator mediator, DbContext context)
    {
        var aggregateRoots = context.ChangeTracker
            .Entries<AggregateRoot>()
            .Where(e => e.Entity.DomainEvents.Any())
            .ToList();

        var domainEvents = aggregateRoots
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();

        aggregateRoots.ForEach(e => e.Entity.ClearDomainEvents());

        foreach (var domainEvent in domainEvents)
        {
            await mediator.Publish(domainEvent);
        }
    }
}
