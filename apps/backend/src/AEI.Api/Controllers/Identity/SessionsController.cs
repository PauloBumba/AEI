using System.Security.Claims;
using AEI.Api.Controllers;
using AEI.Api.Middleware;
using AEI.Application.Identity.Authentication;
using AEI.Application.Identity.Sessions;
using AEI.BuildingBlocks.Application;
using AEI.BuildingBlocks.Application.Response;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AEI.Api.Controllers.Identity;

/// <summary>
/// Auto-serviço de sessões (port do SessionsController do InfraControl,
/// ADR-020): qualquer utilizador autenticado lista e revoga as PRÓPRIAS
/// sessões — um Viewer também precisa ver onde está logado. Revogar a
/// sessão actual derruba o cookie na hora.
/// </summary>
[Route("api/v1/auth/sessions")]
[Authorize]
public sealed class SessionsController(
    ISessionService sessionService,
    ICurrentUserContext currentUser) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null) return Unauthorized(ApiResponse.Fail(["Utilizador não autenticado."]));

        var sessions = await sessionService.ListAsync(userId.Value, CurrentSessionId, cancellationToken);
        return Ok(ApiResponse.Ok(sessions));
    }

    [HttpGet("{sessionId:guid}")]
    public async Task<IActionResult> Get(Guid sessionId, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null) return Unauthorized(ApiResponse.Fail(["Utilizador não autenticado."]));

        // Alheia/expirada/revogada = MESMO 404 do revoke — sem oráculo de sid.
        var item = await sessionService.GetAsync(
            userId.Value, sessionId, CurrentSessionId, cancellationToken);
        return item is null
            ? NotFound(ApiResponse.Fail(["Sessão não encontrada."]))
            : Ok(ApiResponse.Ok(item));
    }

    [HttpDelete("{sessionId:guid}")]
    public async Task<IActionResult> Revoke(Guid sessionId, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null) return Unauthorized(ApiResponse.Fail(["Utilizador não autenticado."]));

        var result = await sessionService.RevokeAsync(userId.Value, sessionId, cancellationToken);
        if (!result.Succeeded)
            return NotFound(ApiResponse.Fail(result.Errors));

        // É a sessão actual: o cookie morre junto, sem esperar o middleware.
        if (CurrentSessionId == sessionId)
            await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);

        return Ok(ApiResponse<object>.Ok());
    }

    [HttpDelete("others")]
    public async Task<IActionResult> RevokeOthers(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null) return Unauthorized(ApiResponse.Fail(["Utilizador não autenticado."]));

        var result = await sessionService.RevokeOthersAsync(userId.Value, CurrentSessionId, cancellationToken);
        return result.Succeeded
            ? Ok(ApiResponse<object>.Ok())
            : BadRequest(ApiResponse.Fail(result.Errors));
    }

    /// <summary>O sid do cookie — parse defensivo (o middleware já é fail-closed).</summary>
    private Guid? CurrentSessionId =>
        Guid.TryParse(User.FindFirst(ActiveSessionMiddleware.SessionIdClaim)?.Value, out var sessionId)
            ? sessionId
            : null;
}
