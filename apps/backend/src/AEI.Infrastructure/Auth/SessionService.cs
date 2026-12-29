using AEI.Application.Common.Interfaces;
using AEI.Application.Identity.Authentication;
using AEI.Application.Identity.Sessions;
using AEI.Domain.Entities;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Auto-serviço de sessões (port do SessionService do InfraControl,
/// ADR-020): revogar é sempre duas escritas — a entidade no banco (fonte
/// da verdade) e o check Revoked no cache partilhado, que é o que derruba
/// o cookie das outras sessões na hora.
/// </summary>
public sealed class SessionService(
    AeiDbContext dbContext,
    ICacheService cache,
    IOptions<SessionLifetimeOptions> sessionOptions)
    : ISessionService
{
    public async Task<IReadOnlyList<UserSessionItem>> ListAsync(
        Guid userId, Guid? currentSessionId, CancellationToken cancellationToken = default)
    {
        var sessions = await dbContext.UserSessions.AsNoTracking()
            .Where(session => session.UserId == userId && session.RevokedAt == null)
            .OrderByDescending(session => session.LastSeenAt)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        return sessions
            .Where(session => session.ExpiresAt > now && session.AbsoluteExpiresAt > now)
            .Select(session => ToItem(session, currentSessionId))
            .ToArray();
    }

    public async Task<UserSessionItem?> GetAsync(
        Guid userId, Guid sessionId, Guid? currentSessionId, CancellationToken cancellationToken = default)
    {
        var session = await dbContext.UserSessions.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId && item.UserId == userId, cancellationToken);

        // Alheia/revogada/expirada = null — o controller responde o MESMO
        // 404 do revoke, sem oráculo de sid.
        return session is { RevokedAt: null } && session.IsActive
            ? ToItem(session, currentSessionId)
            : null;
    }

    public async Task<OperationResult> RevokeAsync(
        Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await dbContext.UserSessions
            .FirstOrDefaultAsync(item => item.Id == sessionId && item.UserId == userId, cancellationToken);

        if (session is null || session.RevokedAt is not null)
            return OperationResult.Failure("Sessão não encontrada.");

        session.Revoke();
        await dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateSessionCacheAsync([session.Id], cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult> RevokeOthersAsync(
        Guid userId, Guid? currentSessionId, CancellationToken cancellationToken = default)
    {
        var sessions = await dbContext.UserSessions
            .Where(session => session.UserId == userId && session.RevokedAt == null)
            .ToListAsync(cancellationToken);

        var revoked = sessions
            .Where(session => currentSessionId is null || session.Id != currentSessionId)
            .ToList();

        foreach (var session in revoked) session.Revoke();
        await dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateSessionCacheAsync(revoked.Select(session => session.Id), cancellationToken);
        return OperationResult.Success();
    }

    public async Task RevokeAllAsync(Guid userId, Guid? exceptSessionId = null, CancellationToken cancellationToken = default)
    {
        var sessions = await dbContext.UserSessions
            .Where(session => session.UserId == userId && session.RevokedAt == null)
            .ToListAsync(cancellationToken);

        var revoked = sessions
            .Where(session => exceptSessionId is null || session.Id != exceptSessionId)
            .ToList();

        foreach (var session in revoked) session.Revoke();
        await dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateSessionCacheAsync(revoked.Select(session => session.Id), cancellationToken);
    }

    private async Task InvalidateSessionCacheAsync(IEnumerable<Guid> sessionIds, CancellationToken cancellationToken)
    {
        foreach (var sessionId in sessionIds)
        {
            await cache.SetAsync(
                ActiveSessionCache.Key(sessionId),
                ActiveSessionCheck.Revoked,
                sessionOptions.Value.CheckInterval,
                cancellationToken);
        }
    }

    private static UserSessionItem ToItem(UserSession session, Guid? currentSessionId)
        => new(
            session.Id,
            session.CreateDateTime,
            session.LastSeenAt,
            session.ExpiresAt,
            session.AbsoluteExpiresAt,
            currentSessionId == session.Id);
}
