using System.Security.Cryptography;
using System.Text;
using AEI.Application.Common.Interfaces;
using AEI.Application.Identity.Authentication;
using AEI.Application.Identity.Sessions;
using AEI.Domain.Entities;
using AEI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Fluxo de autenticação sobre o ASP.NET Core Identity + a tabela
/// UserSessions (port do IdentityAuthenticationService do InfraControl,
/// ADR-018/020): login cria sessão com refresh token de uso único rodado;
/// refresh estica o prazo deslizante até ao teto absoluto; logout revoga.
/// O registo de contas é exclusivo do fluxo de convite (UserInvite).
/// </summary>
public sealed class IdentityAuthenticationService(
    UserManager<AeiUser> userManager,
    AeiDbContext dbContext,
    ICacheService cache,
    IOptions<SessionLifetimeOptions> sessionOptions,
    ILogger<IdentityAuthenticationService> logger)
    : IIdentityAuthenticationService
{
    private TimeSpan SlidingLifetime => sessionOptions.Value.SlidingLifetime;
    private TimeSpan AbsoluteLifetime => sessionOptions.Value.AbsoluteLifetime;

    public async Task<LoginOutcome> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        var identityUser = await userManager.FindByEmailAsync(email);
        if (identityUser is null || !await userManager.CheckPasswordAsync(identityUser, request.Password))
            return LoginOutcome.Failed(LoginFailure.InvalidCredentials);

        if (await userManager.IsLockedOutAsync(identityUser))
            return LoginOutcome.Failed(LoginFailure.AccountUnavailable);

        var roles = await userManager.GetRolesAsync(identityUser);
        var result = await StartSessionAsync(identityUser, roles.ToArray(), cancellationToken);
        logger.LogInformation("User {UserId} signed in (session {SessionId}).", identityUser.Id, result.User.SessionId);
        return LoginOutcome.Success(result);
    }

    public async Task<AuthenticationResult?> RefreshAsync(RefreshSessionRequest request, CancellationToken cancellationToken = default)
    {
        var hash = Hash(request.RefreshToken);
        var session = await dbContext.UserSessions
            .FirstOrDefaultAsync(item => item.RefreshTokenHash == hash, cancellationToken);
        if (session is null || !session.IsActive)
            return null;

        var identityUser = await userManager.FindByIdAsync(session.UserId.ToString());
        if (identityUser is null || await userManager.IsLockedOutAsync(identityUser))
            return null;

        // Rotação: o hash novo substitui o antigo — o refresh token é de uso
        // único; replay do token velho já não encontra sessão activa.
        var refreshToken = GenerateToken();
        session.Refresh(Hash(refreshToken), SlidingLifetime);
        await dbContext.SaveChangesAsync(cancellationToken);

        var roles = (await userManager.GetRolesAsync(identityUser)).ToArray();
        return ToResult(identityUser, roles, session, refreshToken);
    }

    public async Task LogoutAsync(Guid userId, string? refreshToken, Guid? currentSessionId, CancellationToken cancellationToken = default)
    {
        var sessions = await dbContext.UserSessions
            .Where(session => session.UserId == userId && session.RevokedAt == null)
            .ToListAsync(cancellationToken);

        sessions = sessions.Where(session =>
            refreshToken is not null
                ? session.RefreshTokenHash == Hash(refreshToken)
                : currentSessionId is { } sid
                    ? session.Id == sid
                    : true).ToList();

        foreach (var session in sessions) session.Revoke();
        await dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateSessionCacheAsync(sessions.Select(session => session.Id), cancellationToken);
    }

    public async Task<OperationResult> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
            return OperationResult.Failure("O nome de exibição é obrigatório.");

        var identityUser = await userManager.FindByIdAsync(request.UserId.ToString());
        if (identityUser is null)
            return OperationResult.Failure("Utilizador não encontrado.");

        identityUser.DisplayName = request.DisplayName.Trim();
        var result = await userManager.UpdateAsync(identityUser);
        if (!result.Succeeded)
            return OperationResult.Failure(result.Errors.Select(error => error.Description).ToArray());

        return OperationResult.Success();
    }

    private async Task<AuthenticationResult> StartSessionAsync(
        AeiUser identityUser, IReadOnlyCollection<string> roles, CancellationToken cancellationToken)
    {
        var refreshToken = GenerateToken();
        var session = UserSession.Start(
            identityUser.Id, Hash(refreshToken), SlidingLifetime, AbsoluteLifetime);
        dbContext.UserSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResult(identityUser, roles, session, refreshToken);
    }

    private AuthenticationResult ToResult(
        AeiUser identityUser, IReadOnlyCollection<string> roles, UserSession session, string refreshToken)
        => new(
            new AuthenticatedUser(
                identityUser.Id,
                session.Id,
                identityUser.Email ?? "",
                identityUser.DisplayName ?? identityUser.UserName ?? identityUser.Email ?? "",
                roles),
            refreshToken,
            session.ExpiresAt);

    /// <summary>
    /// A segunda escrita da revogação: gravar o check "Revoked" faz o
    /// ActiveSessionMiddleware recusar o cookie na hora — apagar a chave
    /// deixaria um check "Active" velho servir até expirar.
    /// </summary>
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

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
    private static string GenerateToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
