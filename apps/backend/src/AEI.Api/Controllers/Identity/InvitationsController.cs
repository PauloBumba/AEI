using AEI.Api.Controllers;
using AEI.Application.Identity.Commands;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Identity;

/// <summary>
/// Fluxo público do convite de acesso — a página de aceite do link
/// (SECURITY_ARCHITECTURE §2). O token na rota/body é a credencial:
/// preview → aceitar (provisiona conta inactiva) ou recusar →
/// activar (define password, única operação que habilita login).
/// Rate limit "auth" — o token não pode ser brute-forced.
/// </summary>
[Route("api/v1/invites")]
public sealed class InvitationsController(IMediator mediator) : BaseController
{
    /// <summary>Preview do convite (e-mail, roles, estado) — token validado.</summary>
    [EnableRateLimiting("auth")]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Preview(Guid id, [FromQuery] string token, CancellationToken cancellationToken)
    {
        var invite = await mediator.Send(new GetUserInviteQuery(id, token), cancellationToken);
        return invite is null
            ? NotFound(ApiResponse<object>.Fail(["Convite não encontrado."]))
            : Ok(ApiResponse.Ok(invite));
    }

    /// <summary>Aceita o convite — provisiona a conta inactiva.</summary>
    [EnableRateLimiting("auth")]
    [HttpPost("{id:guid}/accept")]
    public async Task<IActionResult> Accept(
        Guid id, [FromBody] InviteTokenRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new AcceptUserInviteCommand(id, body.Token), cancellationToken)));

    /// <summary>Recusa o convite — terminal.</summary>
    [EnableRateLimiting("auth")]
    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(
        Guid id, [FromBody] InviteTokenRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new RejectUserInviteCommand(id, body.Token), cancellationToken)));

    /// <summary>Activa a conta — define a password (única habilitação de login).</summary>
    [EnableRateLimiting("auth")]
    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(
        Guid id, [FromBody] ActivateInviteRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new ActivateUserInviteCommand(
            id, body.Token, body.Password, body.DisplayName), cancellationToken)));

    public sealed record InviteTokenRequest(string Token);

    public sealed record ActivateInviteRequest(string Token, string Password, string? DisplayName = null);
}
