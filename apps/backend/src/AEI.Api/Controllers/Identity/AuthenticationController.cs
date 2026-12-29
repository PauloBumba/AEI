using System.Security.Claims;
using AEI.Api.Controllers;
using AEI.Api.Middleware;
using AEI.Application.Identity.Authentication;
using AEI.BuildingBlocks.Application;
using AEI.BuildingBlocks.Application.Response;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Identity;

/// <summary>
/// Autenticação por cookie + sessões (port do AuthenticationController do
/// InfraControl): login/refresh emitem o cookie do ApplicationScheme com a
/// claim SessionId; /me lê as claims; logout revoga a sessão no banco e no
/// cache; /profile edita o nome de exibição. O registo de contas é
/// exclusivo do fluxo de convite (/api/v1/invites/*).
/// </summary>
[Route("api/v1/auth")]
public sealed class AuthenticationController(IIdentityAuthenticationService authenticationService) : BaseController
{
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var outcome = await authenticationService.LoginAsync(request, cancellationToken);
        if (outcome.Authentication is null)
            return Unauthorized(ApiResponse<object>.Fail(["Credenciais inválidas."]));

        await HttpContext.SignInAsync(
            IdentityConstants.ApplicationScheme, CreatePrincipal(outcome.Authentication.User));
        return Ok(ApiResponse.Ok(outcome.Authentication));
    }

    /// <summary>
    /// Roda o refresh token (uso único): devolve novo cookie + novo token.
    /// O token antigo morre na rotação — replay é 401.
    /// </summary>
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshSessionRequest request, CancellationToken cancellationToken)
    {
        var result = await authenticationService.RefreshAsync(request, cancellationToken);
        if (result is null)
            return Unauthorized(ApiResponse<object>.Fail(["Sessão inválida ou expirada."]));

        await HttpContext.SignInAsync(
            IdentityConstants.ApplicationScheme, CreatePrincipal(result.User));
        return Ok(ApiResponse.Ok(result));
    }

    /// <summary>
    /// Logout: revoga a sessão do refresh token quando vem no corpo; sem
    /// token, revoga a sessão actual (sid do cookie). O cookie morre junto.
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshSessionRequest? request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized(ApiResponse<object>.Fail(["É necessário um utilizador autenticado."]));

        var currentSessionId = Guid.TryParse(
            User.FindFirst(ActiveSessionMiddleware.SessionIdClaim)?.Value, out var sid)
            ? sid
            : (Guid?)null;

        await authenticationService.LogoutAsync(userId, request?.RefreshToken, currentSessionId, cancellationToken);
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return Ok(ApiResponse.Ok());
    }

    /// <summary>
    /// Autoedição do perfil (port do PUT /auth/profile do InfraControl): o
    /// próprio utilizador muda o nome de exibição. O cookie é re-emitido
    /// com a claim actualizada — sem isso o /me leria o nome velho no
    /// reload seguinte. A claim SessionId preserva-se: criar sessão nova
    /// derrubaria a actual.
    /// </summary>
    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileBody request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized(ApiResponse<object>.Fail(["É necessário um utilizador autenticado."]));

        var result = await authenticationService.UpdateProfileAsync(
            new UpdateProfileRequest(userId, request.DisplayName ?? string.Empty), cancellationToken);
        if (!result.Succeeded)
            return BadRequest(ApiResponse<object>.Fail(result.Errors));

        var displayName = (request.DisplayName ?? string.Empty).Trim();
        var identity = (ClaimsIdentity)User.Identity!;
        var claims = identity.Claims
            .Where(claim => claim.Type != "displayName")
            .Append(new Claim("displayName", displayName))
            .ToList();

        await HttpContext.SignInAsync(
            IdentityConstants.ApplicationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(
                claims, identity.AuthenticationType, identity.NameClaimType, identity.RoleClaimType)));

        return Ok(ApiResponse.Ok(new { displayName }));
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray();

        return Ok(ApiResponse.Ok(new
        {
            userId = Guid.TryParse(userId, out var id) ? id : (Guid?)null,
            email = User.FindFirstValue(ClaimTypes.Email),
            displayName = User.FindFirstValue("displayName"),
            sessionId = Guid.TryParse(
                User.FindFirst(ActiveSessionMiddleware.SessionIdClaim)?.Value, out var sid)
                ? sid
                : (Guid?)null,
            roles
        }));
    }

    private static ClaimsPrincipal CreatePrincipal(AuthenticatedUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Email),

            // ADR-020: o cookie diz QUAL sessão é — o ActiveSessionMiddleware
            // confere esta claim a cada request autenticado.
            new(ActiveSessionMiddleware.SessionIdClaim, user.SessionId.ToString())
        };

        // Nome de exibição para a UI (claim própria: ClaimTypes.Name continua
        // sendo o e-mail).
        if (!string.IsNullOrWhiteSpace(user.DisplayName))
            claims.Add(new Claim("displayName", user.DisplayName.Trim()));

        foreach (var role in user.Roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, IdentityConstants.ApplicationScheme));
    }

    /// <summary>Body do PUT /auth/profile — só o nome de exibição é editável.</summary>
    public sealed record UpdateProfileBody(string? DisplayName);
}
