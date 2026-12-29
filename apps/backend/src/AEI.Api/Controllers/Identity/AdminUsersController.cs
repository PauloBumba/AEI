using AEI.Api.Controllers;
using AEI.Application.Identity.Commands;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace AEI.Api.Controllers.Identity;

/// <summary>
/// Gestão de contas admin — convites (multi-role, ciclo de vida completo),
/// listagem e suspensão (ADMIN_PANEL_SPEC §2 `/admin/utilizadores`;
/// SECURITY_ARCHITECTURE §2). Todas as rotas exigem role Admin —
/// enforced pelo IAuthorizedRequest nos pedidos MediatR.
/// </summary>
[Route("api/v1/users")]
public sealed class AdminUsersController(IMediator mediator, IConfiguration configuration) : BaseController
{
    private string? PublicBaseUrl => configuration["Identity:PublicBaseUrl"];

    /// <summary>Lista contas — id, e-mail, roles, estado de suspensão.</summary>
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new ListUsersQuery(), cancellationToken)));

    /// <summary>Emite convite multi-role — devolve o token cru UMA vez + link de aceite.</summary>
    [HttpPost("invites")]
    public async Task<IActionResult> CreateInvite(
        [FromBody] CreateInviteRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new CreateUserInviteCommand(
            body.Email, body.Roles ?? [], body.ExpiresInDays, body.Notes, PublicBaseUrl),
            cancellationToken)));

    /// <summary>Lista convites com estado (pending|accepted|activated|rejected|expired|cancelled).</summary>
    [HttpGet("invites")]
    public async Task<IActionResult> ListInvites(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new ListUserInvitesQuery(), cancellationToken)));

    /// <summary>Actualiza as roles de um convite pendente.</summary>
    [HttpPut("invites/{id:guid}/roles")]
    public async Task<IActionResult> SetRoles(
        Guid id, [FromBody] SetRolesRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new SetUserInviteRolesCommand(id, body.Roles ?? []), cancellationToken)));

    /// <summary>Reemite token (reenviar link) — o anterior morre; devolve o novo uma vez.</summary>
    [HttpPost("invites/{id:guid}/rotate-token")]
    public async Task<IActionResult> RotateToken(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new RotateUserInviteTokenCommand(id, PublicBaseUrl), cancellationToken)));

    /// <summary>Cancela convite pendente.</summary>
    [HttpPost("invites/{id:guid}/cancel")]
    public async Task<IActionResult> CancelInvite(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new CancelUserInviteCommand(id), cancellationToken)));

    /// <summary>Suspende conta (lockout) — não a si próprio nem último admin.</summary>
    [HttpPost("{id:guid}/suspend")]
    public async Task<IActionResult> Suspend(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new SuspendUserCommand(id), cancellationToken)));

    /// <summary>Reverte suspensão.</summary>
    [HttpPost("{id:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new ReactivateUserCommand(id), cancellationToken)));

    public sealed record CreateInviteRequest(
        string Email, IReadOnlyCollection<string>? Roles = null,
        int? ExpiresInDays = null, string? Notes = null);

    public sealed record SetRolesRequest(IReadOnlyCollection<string>? Roles);
}
