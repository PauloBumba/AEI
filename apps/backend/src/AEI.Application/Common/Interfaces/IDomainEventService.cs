using AEI.Domain.Common.Events;

namespace AEI.Application.Common.Interfaces;

/// <summary>
/// Publica um domain event no Outbox — chamado pelo OutboxDispatchHandler
/// dentro da mesma transação do SaveChanges dos dados de negócio.
/// </summary>
public interface IDomainEventService
{
    Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
