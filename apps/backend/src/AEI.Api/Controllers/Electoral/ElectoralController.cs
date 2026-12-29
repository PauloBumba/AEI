using AEI.Api.Controllers;
using AEI.Application.Electoral.Commands;
using AEI.Application.Electoral.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Electoral;

/// <summary>
/// Dados eleitorais oficiais — leitura pública (o observatório é aberto).
/// Queries CQRS via MediatR; resposta no envelope ApiResponse.
/// </summary>
[Route("api/v1/electoral")]
[EnableRateLimiting("public")]
public sealed class ElectoralController(IMediator mediator) : BaseController
{
    [HttpGet("provinces")]
    public async Task<IActionResult> Provinces(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetProvincesQuery(), cancellationToken)));

    [HttpGet("elections")]
    public async Task<IActionResult> Elections(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetElectionsQuery(), cancellationToken)));

    [HttpGet("results")]
    public async Task<IActionResult> Results(
        [FromQuery] int? electionId, [FromQuery] int? provinceId,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetElectionResultsQuery(electionId, provinceId), cancellationToken)));

    /// <summary>
    /// Ingestão versionada de resultados oficiais — cada chamada cria uma
    /// nova versão (supersedes), nunca UPDATE. Roles Admin|Operator
    /// (AuthorizationBehavior via IAuthorizedRequest).
    /// </summary>
    [Authorize]
    [HttpPost("results")]
    public async Task<IActionResult> PublishResults(
        PublishElectoralResultsCommand command, CancellationToken cancellationToken)
    {
        var published = await mediator.Send(command, cancellationToken);
        return Ok(ApiResponse.Ok(published));
    }
}
