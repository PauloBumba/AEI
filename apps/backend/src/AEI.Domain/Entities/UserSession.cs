using AEI.Domain.Common;
using AEI.Domain.Common.Entities;
using AEI.Domain.Events;

namespace AEI.Domain.Entities;

/// <summary>
/// Sessão de utilizador (port do UserSession do InfraControl, ADR-018/020):
/// cada login cria uma sessão com refresh token (só o hash persiste) e dois
/// prazos — o deslizante estica a cada Refresh, o absoluto é o teto que o
/// deslizante nunca ultrapassa. Revogar é terminal.
/// </summary>
public sealed class UserSession : AggregateRoot
{
    public Guid UserId { get; private set; }
    public string RefreshTokenHash { get; private set; } = string.Empty;
    public DateTime LastSeenAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime AbsoluteExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    public bool IsActive
    {
        get
        {
            var now = AppTimeProvider.Current.GetUtcNow().UtcDateTime;
            return RevokedAt is null && ExpiresAt > now && AbsoluteExpiresAt > now;
        }
    }

    private UserSession() { }

    private UserSession(Guid userId, string refreshTokenHash, DateTime expiresAt, DateTime absoluteExpiresAt)
    {
        if (userId == Guid.Empty) throw new ArgumentException("O id do utilizador é obrigatório.", nameof(userId));
        if (string.IsNullOrWhiteSpace(refreshTokenHash)) throw new ArgumentException("O hash do refresh token é obrigatório.", nameof(refreshTokenHash));

        var now = AppTimeProvider.Current.GetUtcNow().UtcDateTime;
        if (expiresAt <= now) throw new ArgumentException("A expiração da sessão deve estar no futuro.", nameof(expiresAt));
        if (absoluteExpiresAt <= now) throw new ArgumentException("A expiração absoluta da sessão deve estar no futuro.", nameof(absoluteExpiresAt));
        if (absoluteExpiresAt < expiresAt) throw new ArgumentException("O teto absoluto não pode ser anterior ao prazo deslizante.", nameof(absoluteExpiresAt));

        UserId = userId;
        RefreshTokenHash = refreshTokenHash;
        LastSeenAt = now;
        ExpiresAt = expiresAt;
        AbsoluteExpiresAt = absoluteExpiresAt;
        RaiseDomainEvent(new UserSessionStartedDomainEvent(Id, UserId));
    }

    public static UserSession Start(Guid userId, string refreshTokenHash, TimeSpan lifetime, TimeSpan absoluteLifetime)
    {
        if (lifetime <= TimeSpan.Zero) throw new ArgumentException("O prazo deslizante deve ser positivo.", nameof(lifetime));
        if (absoluteLifetime <= TimeSpan.Zero) throw new ArgumentException("O prazo absoluto deve ser positivo.", nameof(absoluteLifetime));
        if (absoluteLifetime < lifetime) throw new ArgumentException("O teto absoluto não pode ser menor que o prazo deslizante.", nameof(absoluteLifetime));

        var now = AppTimeProvider.Current.GetUtcNow().UtcDateTime;
        return new UserSession(userId, refreshTokenHash, now.Add(lifetime), now.Add(absoluteLifetime));
    }

    /// <summary>
    /// Roda o refresh token e estica o prazo deslizante — nunca além do teto
    /// absoluto (sessão ativa não vive para sempre).
    /// </summary>
    public void Refresh(string refreshTokenHash, TimeSpan lifetime)
    {
        if (!IsActive) throw new InvalidOperationException("A sessão não está ativa.");
        if (string.IsNullOrWhiteSpace(refreshTokenHash)) throw new ArgumentException("O hash do refresh token é obrigatório.", nameof(refreshTokenHash));

        RefreshTokenHash = refreshTokenHash;
        LastSeenAt = AppTimeProvider.Current.GetUtcNow().UtcDateTime;
        ExpiresAt = LastSeenAt.Add(lifetime);
        if (ExpiresAt > AbsoluteExpiresAt) ExpiresAt = AbsoluteExpiresAt;
        Touch();
        RaiseDomainEvent(new UserSessionRefreshedDomainEvent(Id, UserId));
    }

    public void Revoke()
    {
        if (RevokedAt is not null) return;
        RevokedAt = AppTimeProvider.Current.GetUtcNow().UtcDateTime;
        Touch();
        RaiseDomainEvent(new UserSessionRevokedDomainEvent(Id, UserId));
    }
}
