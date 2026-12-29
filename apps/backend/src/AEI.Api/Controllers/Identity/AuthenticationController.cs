using System.Security.Claims;
using AEI.Api.Controllers;
using AEI.Application.Identity.Authentication;
using AEI.BuildingBlocks.Application.Response;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AEI.Api.Controllers.Identity;

/// <summary>
/// Autenticação por cookie (mesmo padrão do InfraControl): register/login
/// emitem o cookie do scheme ApplicationScheme; /me lê as claims; logout
/// revoga o cookie. Erros sobem no envelope ApiResponse.
/// </summary>
[Route("api/v1/auth")]
public sealed class AuthenticationController(IIdentityAuthenticationService authenticationService) : BaseController
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        var result = await authenticationService.RegisterAsync(request, cancellationToken);
        return result.Succeeded
            ? StatusCode(StatusCodes.Status201Created, ApiResponse<object>.Ok())
            : Conflict(ApiResponse<object>.Fail(result.Errors));
    }

    [AllowAnonymous]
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

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return Ok(ApiResponse.Ok());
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
            roles
        }));
    }

    private static ClaimsPrincipal CreatePrincipal(AuthenticatedUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Email)
        };

        // Nome de exibição para a UI (claim própria: ClaimTypes.Name continua
        // sendo o e-mail).
        if (!string.IsNullOrWhiteSpace(user.DisplayName))
            claims.Add(new Claim("displayName", user.DisplayName.Trim()));

        foreach (var role in user.Roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, IdentityConstants.ApplicationScheme));
    }
}
