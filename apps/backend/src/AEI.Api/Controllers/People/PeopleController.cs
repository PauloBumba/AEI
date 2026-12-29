using AEI.Api.Controllers;
using AEI.Application.People.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AEI.Api.Controllers.People;

/// <summary>
/// Pessoas públicas — perfil, mandatos, vínculos partidários e
/// candidaturas formais (DOMAIN_MODEL.md §2). Leitura pública;
/// Person ≠ Candidacy ≠ cargo.
/// </summary>
[Route("api/v1")]
public sealed class PeopleController(IMediator mediator) : BaseController
{
    [HttpGet("people")]
    public async Task<IActionResult> People(
        [FromQuery] string? term, [FromQuery] int take,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetPeopleQuery(term, take), cancellationToken)));

    [HttpGet("people/{idOrSlug}")]
    public async Task<IActionResult> Person(string idOrSlug, CancellationToken cancellationToken)
    {
        var result = int.TryParse(idOrSlug, out var id)
            ? await mediator.Send(new GetPersonQuery(Id: id), cancellationToken)
            : await mediator.Send(new GetPersonQuery(Slug: idOrSlug), cancellationToken);

        return result is null
            ? NotFound(ApiResponse.Fail(["Pessoa não encontrada."]))
            : Ok(ApiResponse.Ok(result));
    }

    [HttpGet("parties/{partyId:int}/history")]
    public async Task<IActionResult> PartyHistory(int partyId, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetPartyHistoryQuery(partyId), cancellationToken)));

    [HttpGet("coalitions")]
    public async Task<IActionResult> Coalitions(
        [FromQuery] int? electionId, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetCoalitionsQuery(electionId), cancellationToken)));
}
