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

/// <summary>Sessão iniciada no login — trilha de auditoria de acessos.</summary>
public sealed class UserSessionStartedDomainEvent : DomainEvent
{
    public UserSessionStartedDomainEvent(Guid sessionId, Guid userId)
    {
        SessionId = sessionId;
        UserId = userId;
    }

    public Guid SessionId { get; }
    public Guid UserId { get; }
    public override string EventType => nameof(UserSessionStartedDomainEvent);
}

/// <summary>Refresh token rodado — a sessão deslizante esticou.</summary>
public sealed class UserSessionRefreshedDomainEvent : DomainEvent
{
    public UserSessionRefreshedDomainEvent(Guid sessionId, Guid userId)
    {
        SessionId = sessionId;
        UserId = userId;
    }

    public Guid SessionId { get; }
    public Guid UserId { get; }
    public override string EventType => nameof(UserSessionRefreshedDomainEvent);
}

/// <summary>Sessão revogada (logout, "sair dos outros", suspensão).</summary>
public sealed class UserSessionRevokedDomainEvent : DomainEvent
{
    public UserSessionRevokedDomainEvent(Guid sessionId, Guid userId)
    {
        SessionId = sessionId;
        UserId = userId;
    }

    public Guid SessionId { get; }
    public Guid UserId { get; }
    public override string EventType => nameof(UserSessionRevokedDomainEvent);
}
