using AEI.Api.Controllers;
using AEI.Application.Research.Commands;
using AEI.Application.Research.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Research;

/// <summary>
/// Research Desk — anónimo (sem login; AnonymousId só correlaciona a
/// conversa). Toda resposta cita registos reais ou declara honestamente
/// que não tem. A pesquisa web é um endpoint separado, sempre rotulada
/// como não verificada.
/// </summary>
[Route("api/v1/research")]
[EnableRateLimiting("public")]
public sealed class ResearchController(IMediator mediator) : BaseController
{
    [AllowAnonymous]
    [HttpPost("ask")]
    public async Task<IActionResult> Ask(
        AskResearchQuestionCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));

    [AllowAnonymous]
    [HttpGet("gaps")]
    public async Task<IActionResult> Gaps(CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new GetResearchGapsQuery(), cancellationToken)));

    [AllowAnonymous]
    [HttpPost("web")]
    public async Task<IActionResult> Web(
        SearchWebQuery query, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(query, cancellationToken)));
}
