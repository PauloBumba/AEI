using AEI.Api.Controllers;
using AEI.Application.Timeline.Commands;
using AEI.Application.Timeline.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Timeline;

/// <summary>
/// Linha do tempo pública — ciclos/rondas/marcos eleitorais, eventos
/// políticos, declarações e propostas com proveniência
/// (DOMAIN_MODEL.md §3/§4). Alimenta /api/catalog/events do portal.
/// </summary>
[Route("api/v1")]
[EnableRateLimiting("public")]
public sealed class TimelineController(IMediator mediator) : BaseController
{
    [HttpGet("elections/cycles")]
    public async Task<IActionResult> Cycles(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetElectionCyclesQuery(), cancellationToken)));

    [HttpGet("elections/rounds")]
    public async Task<IActionResult> Rounds(
        [FromQuery] int? electionId, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetElectionRoundsQuery(electionId), cancellationToken)));

    [HttpGet("elections/timeline")]
    public async Task<IActionResult> ElectionTimeline(
        [FromQuery] int? electionId, [FromQuery] int take,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetElectionTimelineQuery(electionId, take), cancellationToken)));

    [HttpGet("events")]
    public async Task<IActionResult> Events(
        [FromQuery] string? entityType, [FromQuery] string? entityReference,
        [FromQuery] string? territoryCode, [FromQuery] int take,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetPoliticalEventsQuery(entityType, entityReference, territoryCode, take),
            cancellationToken)));

    [HttpGet("statements")]
    public async Task<IActionResult> Statements(
        [FromQuery] int? personId, [FromQuery] int take,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetPublicStatementsQuery(personId, take), cancellationToken)));

    [HttpGet("proposals")]
    public async Task<IActionResult> Proposals(
        [FromQuery] int? electionId, [FromQuery] int? partyId, [FromQuery] int take,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetProposalsQuery(electionId, partyId, take), cancellationToken)));

    // ── Write-side editorial (ADMIN_PANEL_SPEC /admin/acontecimentos,
    //    /admin/eleicoes, /admin/claims) ──
    // Autorização por roles no pipeline CQRS (Admin|Operator) + auditoria.

    [Authorize]
    [HttpPost("elections/cycles")]
    public async Task<IActionResult> RegisterCycle(
        RegisterElectionCycleCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));

    [Authorize]
    [HttpPost("elections/rounds")]
    public async Task<IActionResult> RegisterRound(
        RegisterElectionRoundCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));

    [Authorize]
    [HttpPost("elections/timeline")]
    public async Task<IActionResult> RegisterTimelineEntry(
        RegisterElectionTimelineEntryCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));

    [Authorize]
    [HttpPost("events")]
    public async Task<IActionResult> RegisterEvent(
        RegisterPoliticalEventCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));

    [Authorize]
    [HttpPost("statements")]
    public async Task<IActionResult> RegisterStatement(
        RegisterPublicStatementCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));

    [Authorize]
    [HttpPost("proposals")]
    public async Task<IActionResult> RegisterProposal(
        RegisterProposalCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));
}
