using AEI.Domain.Common.Events;

namespace AEI.Domain.Events;

/// <summary>
/// Utilizador registado — ponto de integração para consumidores futuros
/// (auditoria, notificações, métricas). Convenção: eventos vivem em
/// AEI.Domain.Events para o OutboxDispatcher resolver por nome.
/// </summary>
public sealed class UserRegisteredDomainEvent : DomainEvent
{
    public UserRegisteredDomainEvent(Guid userId, string email)
    {
        UserId = userId;
        Email = email;
    }

    public Guid UserId { get; }
    public string Email { get; }
    public override string EventType => nameof(UserRegisteredDomainEvent);
}
