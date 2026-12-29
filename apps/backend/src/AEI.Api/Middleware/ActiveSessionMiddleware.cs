using System.Security.Claims;
using AEI.Application.Identity.Sessions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace AEI.Api.Middleware;

/// <summary>
/// Port do ActiveSessionMiddleware do InfraControl (ADR-020): depois da
/// autenticação por cookie, confere a claim SessionId contra a tabela
/// UserSessions (via cache de check interval curto). Sessão revogada ou
/// expirada → sign-out + 401 — o cookie morre na hora, não quando o
/// ExpireTimeSpan do cookie rebenta. Fail-closed: cookie autenticado sem
/// claim SessionId válida também é recusado.
/// </summary>
public sealed class ActiveSessionMiddleware(RequestDelegate next)
{
    /// <summary>Claim que identifica a sessão do cookie (UserSession.Id).</summary>
    public const string SessionIdClaim = "sessionId";

    public async Task InvokeAsync(HttpContext context, IActiveSessionReader sessionReader)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var sidValue = context.User.FindFirstValue(SessionIdClaim);
            var sessionId = Guid.TryParse(sidValue, out var parsed) ? parsed : (Guid?)null;

            var status = sessionId is { } id
                ? await sessionReader.GetStatusAsync(id, context.RequestAborted)
                : ActiveSessionStatus.Unknown;

            if (status != ActiveSessionStatus.Active)
            {
                await context.SignOutAsync(IdentityConstants.ApplicationScheme);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
        }

        await next(context);
    }
}
