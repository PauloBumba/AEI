using AEI.Application.Identity.Authentication;

namespace AEI.Application.Identity.Sessions;

/// <summary>
/// Prazos das sessões de utilizador (port do SessionLifetimeOptions do
/// InfraControl, ADR-018): o deslizante estica a cada refresh; o absoluto é
/// o teto que o deslizante nunca ultrapassa. CheckInterval é o TTL do
/// check Active/Revoked no cache — a revogação grava o negativo na hora.
/// </summary>
public sealed class SessionLifetimeOptions
{
    public const string SectionName = "Identity:Session";

    /// <summary>"hh:mm:ss" — ex.: 12:00:00.</summary>
    public TimeSpan SlidingLifetime { get; set; } = TimeSpan.FromHours(12);

    /// <summary>"d.hh:mm:ss" — ex.: 30.00:00:00.</summary>
    public TimeSpan AbsoluteLifetime { get; set; } = TimeSpan.FromDays(30);

    /// <summary>"hh:mm:ss" — ex.: 00:00:30.</summary>
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromSeconds(30);
}

/// <summary>
/// Auto-serviço de sessões (port do ISessionService do InfraControl,
/// ADR-020): o utilizador lista e revoga as PRÓPRIAS sessões. Revogar é
/// sempre duas escritas — a entidade no banco (fonte da verdade) e o check
/// Revoked no cache — sem a segunda, o cookie de outra instância
/// sobreviveria até ao CheckInterval.
/// </summary>
public interface ISessionService
{
    /// <summary>Sessões activas do utilizador, da mais recente para a mais antiga.</summary>
    Task<IReadOnlyList<UserSessionItem>> ListAsync(
        Guid userId, Guid? currentSessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revoga UMA sessão do utilizador. Inexistente e de outra pessoa
    /// respondem a MESMA mensagem — o cliente não vira oráculo do sid.
    /// </summary>
    Task<OperationResult> RevokeAsync(
        Guid userId, Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>A própria sessão activa; alheia/revogada/expirada = null (mesmo 404 do revoke).</summary>
    Task<UserSessionItem?> GetAsync(
        Guid userId, Guid sessionId, Guid? currentSessionId, CancellationToken cancellationToken = default);

    /// <summary>Revoga todas as sessões do utilizador menos a actual.</summary>
    Task<OperationResult> RevokeOthersAsync(
        Guid userId, Guid? currentSessionId, CancellationToken cancellationToken = default);

    /// <summary>Revoga TODAS as sessões activas do utilizador (suspensão admin).</summary>
    Task RevokeAllAsync(Guid userId, Guid? exceptSessionId = null, CancellationToken cancellationToken = default);
}

/// <summary>Linha da tela de sessões. IsCurrent marca a sessão do cookie actual.</summary>
public sealed record UserSessionItem(
    Guid Id,
    DateTime CreatedAt,
    DateTime LastSeenAt,
    DateTime ExpiresAt,
    DateTime AbsoluteExpiresAt,
    bool IsCurrent);

/// <summary>Estado da sessão visto pelo ActiveSessionMiddleware.</summary>
public enum ActiveSessionStatus
{
    Active,
    Revoked,
    Expired,
    Unknown
}

/// <summary>Check cacheado da sessão — o negativo (Revoked) é também o que derruba o cookie.</summary>
public sealed record ActiveSessionCheck(ActiveSessionStatus Status)
{
    public static readonly ActiveSessionCheck Active = new(ActiveSessionStatus.Active);
    public static readonly ActiveSessionCheck Revoked = new(ActiveSessionStatus.Revoked);
}

/// <summary>
/// Leitura do estado da sessão para o middleware — cache primeiro (check
/// interval curto), banco como fonte da verdade. Port do
/// ActiveSessionReader do InfraControl.
/// </summary>
public interface IActiveSessionReader
{
    Task<ActiveSessionStatus> GetStatusAsync(Guid sessionId, CancellationToken cancellationToken = default);
}

/// <summary>Chave partilhada do check de sessão no cache (leitura e revogação usam a mesma).</summary>
public static class ActiveSessionCache
{
    public static string Key(Guid sessionId) => $"identity:session:{sessionId}";
}
