using AEI.Domain.Common.Events;

namespace AEI.Domain.Common.Entities;

public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected AggregateRoot() { }

    protected AggregateRoot(Guid id) : base(id) { }

    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    /// <summary>
    /// Remove um evento pendente específico — um evento levantado por engano
    /// não pode ser publicado.
    /// </summary>
    protected void RemoveDomainEvent<TEvent>() where TEvent : IDomainEvent
        => _domainEvents.RemoveAll(domainEvent => domainEvent is TEvent);

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
