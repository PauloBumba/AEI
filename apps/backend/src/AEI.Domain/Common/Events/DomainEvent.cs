using AEI.Domain.Common;
using MediatR;

namespace AEI.Domain.Common.Events;

public abstract class DomainEvent : IDomainEvent
{
    // `init` obrigatório: o dispatcher desserializa o payload e o consumer
    // usa o EventId ORIGINAL para idempotência (ProcessedMessage) — com
    // `{ get; }` puro o STJ descartava o valor do JSON e gerava um GUID
    // novo no round-trip.
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = AppTimeProvider.Current.GetUtcNow().UtcDateTime;
    public abstract string EventType { get; }
    public virtual int Version => 1;
}
