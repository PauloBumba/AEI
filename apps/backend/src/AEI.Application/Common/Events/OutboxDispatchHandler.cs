using AEI.Application.Common.Interfaces;
using AEI.Domain.Common.Events;
using MediatR;

namespace AEI.Application.Common.Events;

/// <summary>
/// Todo domain event publicado pelo DbContext vira OutboxMessage na mesma
/// transação dos dados de negócio — nunca "DB commit → broker" sem garantia.
/// O OutboxDispatcher publica depois no IEventBus.
/// </summary>
public sealed class OutboxDispatchHandler<TEvent>(IDomainEventService domainEventService)
    : INotificationHandler<TEvent>
    where TEvent : IDomainEvent
{
    public Task Handle(TEvent notification, CancellationToken cancellationToken)
        => domainEventService.PublishAsync(notification, cancellationToken);
}
