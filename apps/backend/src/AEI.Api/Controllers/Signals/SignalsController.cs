using AEI.Api.Controllers;
using AEI.Application.Signals.Commands;
using AEI.Application.Signals.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Signals;

/// <summary>
/// Sinais públicos — leitura pública. Agregados de atenção, publicações
/// coletadas e estado do pipeline de ingestão. Menções/sentimento são
/// sinais, nunca intenção de voto (DOMAIN_MODEL.md §9).
/// </summary>
[Route("api/v1/signals")]
[EnableRateLimiting("public")]
public sealed class SignalsController(IMediator mediator) : BaseController
{
    [HttpGet("platforms")]
    public async Task<IActionResult> Platforms(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetSocialPlatformsQuery(), cancellationToken)));

    [HttpGet("attention")]
    public async Task<IActionResult> Attention(
        [FromQuery] int days = 7, [FromQuery] string? scope = null,
        [FromQuery] string? provinceCode = null, [FromQuery] string? entityType = null,
        [FromQuery] string? entityReference = null,
        CancellationToken cancellationToken = default)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetAttentionMetricsQuery(days, scope, provinceCode, entityType, entityReference),
            cancellationToken)));

    [HttpGet("publications")]
    public async Task<IActionResult> Publications(
        [FromQuery] int? platformId, [FromQuery] string? entityType = null,
        [FromQuery] string? entityReference = null, [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetSocialPublicationsQuery(platformId, entityType, entityReference, take),
            cancellationToken)));

    /// <summary>Alvos monitorizados — transparência do que é observado.</summary>
    [HttpGet("targets")]
    public async Task<IActionResult> Targets(
        [FromQuery] int? platformId, [FromQuery] string? kind = null,
        [FromQuery] bool? active = null, CancellationToken cancellationToken = default)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetMonitorTargetsQuery(platformId, kind, active), cancellationToken)));

    /// <summary>Regista alvo de monitorização — Admin|Operator, auditado.</summary>
    [HttpPost("targets")]
    public async Task<IActionResult> CreateTarget(
        [FromBody] CreateMonitorTargetRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new CreateMonitorTargetCommand(
            body.PlatformId, body.Kind, body.Reference, body.DisplayName,
            body.CandidateId, body.PartyId, body.Active), cancellationToken)));

    /// <summary>Actualiza alvo (displayName/vínculos/active) — Admin|Operator.</summary>
    [HttpPut("targets/{id:int}")]
    public async Task<IActionResult> UpdateTarget(
        int id, [FromBody] UpdateMonitorTargetRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new UpdateMonitorTargetCommand(
            id, body.DisplayName, body.CandidateId, body.PartyId, body.Active),
            cancellationToken)));

    public sealed record CreateMonitorTargetRequest(
        int PlatformId, string Kind, string Reference, string? DisplayName,
        int? CandidateId, int? PartyId, bool Active = true);

    public sealed record UpdateMonitorTargetRequest(
        string? DisplayName, int? CandidateId, int? PartyId, bool Active = true);

    /// <summary>Regista corrida do pipeline de recolha — Admin|Operator.</summary>
    [HttpPost("collection-runs")]
    public async Task<IActionResult> RecordRun(
        [FromBody] RecordCollectionRunRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RecordCollectionRunCommand(
            body.PlatformId, body.CollectorName, body.TargetId, body.StartedAt,
            body.Status, body.FinishedAt, body.ItemsCollected, body.ItemsRejected,
            body.Error, body.CorrelationId), cancellationToken)));

    /// <summary>Fecha corrida 'running' com resultado terminal — Admin|Operator.</summary>
    [HttpPost("collection-runs/{id:int}/complete")]
    public async Task<IActionResult> CompleteRun(
        int id, [FromBody] CompleteCollectionRunRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new CompleteCollectionRunCommand(
            id, body.Status, body.ItemsCollected, body.ItemsRejected, body.Error),
            cancellationToken)));

    public sealed record RecordCollectionRunRequest(
        int PlatformId, string CollectorName, int? TargetId,
        DateTime? StartedAt, string? Status, DateTime? FinishedAt,
        int ItemsCollected, int ItemsRejected, string? Error, string? CorrelationId);

    public sealed record CompleteCollectionRunRequest(
        string Status, int ItemsCollected, int ItemsRejected, string? Error);

    [HttpGet("pipeline")]
    public async Task<IActionResult> Pipeline(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetPipelineStatusQuery(), cancellationToken)));
}
