using AEI.Application.Common.Interfaces;
using AEI.Application.Identity.Sessions;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Leitura do estado da sessão para o ActiveSessionMiddleware — cache
/// primeiro (check interval curto), banco como fonte da verdade. Port do
/// ActiveSessionReader do InfraControl: o check "Active" fica cacheado
/// pelo CheckInterval; a revogação grava "Revoked" na hora.
/// </summary>
public sealed class ActiveSessionReader(
    AeiDbContext dbContext,
    ICacheService cache,
    IOptions<SessionLifetimeOptions> sessionOptions)
    : IActiveSessionReader
{
    public async Task<ActiveSessionStatus> GetStatusAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var key = ActiveSessionCache.Key(sessionId);
        var cached = await cache.GetAsync<ActiveSessionCheck>(key, cancellationToken);
        if (cached is not null)
            return cached.Status;

        var session = await dbContext.UserSessions.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        var status = session switch
        {
            null => ActiveSessionStatus.Unknown,
            { RevokedAt: not null } => ActiveSessionStatus.Revoked,
            _ when !session.IsActive => ActiveSessionStatus.Expired,
            _ => ActiveSessionStatus.Active
        };

        // Só cacheia o positivo — o negativo é sempre relido do banco (uma
        // sessão revogada não pode "ressuscitar" por cache velho).
        if (status == ActiveSessionStatus.Active)
        {
            await cache.SetAsync(key, ActiveSessionCheck.Active,
                sessionOptions.Value.CheckInterval, cancellationToken);
        }

        return status;
    }
}
