using MediatR;

namespace AEI.Domain.Common.Events;

public interface IDomainEvent : INotification, AEI.BuildingBlocks.Domain.IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
    string EventType { get; }
    int Version { get; }
}
