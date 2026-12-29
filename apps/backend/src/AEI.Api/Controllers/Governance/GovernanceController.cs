using AEI.Api.Controllers;
using AEI.Application.Governance.Commands;
using AEI.Application.Governance.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Governance;

/// <summary>
/// Governação — auditoria, estado de publicação e papéis
/// (DOMAIN_MODEL.md §7). Auditoria restrita a Admin|Operator via
/// IAuthorizedRequest (snapshots Before/After são dados operacionais);
/// estados de publicação e papéis são leitura pública.
/// </summary>
[Route("api/v1/governance")]
[EnableRateLimiting("public")]
public sealed class GovernanceController(IMediator mediator) : BaseController
{
    [HttpGet("audit")]
    public async Task<IActionResult> Audit(
        [FromQuery] string? entityType, [FromQuery] int? entityId,
        [FromQuery] string? action, [FromQuery] int take,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetAuditLogQuery(entityType, entityId, action, take), cancellationToken)));

    [HttpGet("publication-status")]
    public async Task<IActionResult> PublicationStatus(
        [FromQuery] string? entityType, [FromQuery] string? status,
        [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetPublicationStatusesQuery(entityType, status, take), cancellationToken)));

    /// <summary>Muda estado de publicação (draft→review→published|archived) — Admin|Operator.</summary>
    [HttpPost("publication-status")]
    public async Task<IActionResult> ChangePublicationStatus(
        [FromBody] ChangePublicationStatusRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new ChangePublicationStatusCommand(
            body.EntityType, body.EntityId, body.Status), cancellationToken)));

    public sealed record ChangePublicationStatusRequest(
        string EntityType, int EntityId, string Status);

    [HttpGet("roles")]
    public async Task<IActionResult> Roles(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetRolesQuery(), cancellationToken)));
}
