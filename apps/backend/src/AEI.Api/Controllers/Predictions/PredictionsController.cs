using AEI.Api.Controllers;
using AEI.Application.Predictions.Commands;
using AEI.Application.Predictions.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Predictions;

/// <summary>
/// Previsões e sondagens — leitura pública. Toda estimativa carrega
/// intervalo de incerteza e disclaimer explícito: nunca se apresenta
/// como resultado oficial (DOMAIN_MODEL.md §9, "atenção ≠ intenção de voto").
/// </summary>
[Route("api/v1")]
[EnableRateLimiting("public")]
public sealed class PredictionsController(IMediator mediator) : BaseController
{
    [HttpGet("predictions/latest")]
    public async Task<IActionResult> Latest(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetLatestPredictionQuery(), cancellationToken)));

    [HttpGet("predictions/runs")]
    public async Task<IActionResult> Runs(
        [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetPredictionRunsQuery(take), cancellationToken)));

    [HttpGet("predictions/backtests")]
    public async Task<IActionResult> Backtests(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetBacktestResultsQuery(), cancellationToken)));

    [HttpGet("polls")]
    public async Task<IActionResult> Polls(
        [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetPollingSurveysQuery(take), cancellationToken)));

    /// <summary>Regista sondagem com resultados — Admin|Operator, auditado.</summary>
    [HttpPost("polls")]
    public async Task<IActionResult> RegisterPoll(
        [FromBody] RegisterPollingSurveyRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RegisterPollingSurveyCommand(
            body.Pollster, body.FieldworkStart, body.FieldworkEnd, body.SampleSize,
            body.Methodology, body.SourceReference,
            body.Results?.Select(r => new PollingResultInput(
                r.CandidacyId, r.Percentage, r.MarginOfError)).ToList()),
            cancellationToken)));

    public sealed record RegisterPollingSurveyRequest(
        string Pollster, DateTime FieldworkStart, DateTime FieldworkEnd,
        int SampleSize, string? Methodology, string? SourceReference,
        IReadOnlyList<PollingResultRequest>? Results);

    public sealed record PollingResultRequest(
        int? CandidacyId, decimal Percentage, decimal? MarginOfError);
}
