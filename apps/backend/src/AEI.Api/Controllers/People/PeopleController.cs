using AEI.Api.Controllers;
using AEI.Application.People.Commands;
using AEI.Application.People.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.People;

/// <summary>
/// Pessoas públicas — perfil, mandatos, vínculos partidários e
/// candidaturas formais (DOMAIN_MODEL.md §2). Leitura pública;
/// Person ≠ Candidacy ≠ cargo.
/// </summary>
[Route("api/v1")]
[EnableRateLimiting("public")]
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

    // ── Write-side editorial (ADMIN_PANEL_SPEC /admin/pessoas) ──
    // Autorização por roles no pipeline CQRS (Admin|Operator) + auditoria.

    [Authorize]
    [HttpPost("people")]
    public async Task<IActionResult> RegisterPerson(
        RegisterPersonCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));

    [Authorize]
    [HttpPost("people/{personId:int}/mandates")]
    public async Task<IActionResult> AddMandate(
        int personId, AddMandateBody body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new AddMandateCommand(
            personId, body.Office, body.StartedAt, body.EndedAt,
            body.TerritoryCode, body.ElectionId), cancellationToken)));

    [Authorize]
    [HttpPost("people/{personId:int}/memberships")]
    public async Task<IActionResult> AddMembership(
        int personId, AddMembershipBody body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new AddPartyMembershipCommand(
            personId, body.PartyId, body.StartedAt, body.EndedAt, body.Role), cancellationToken)));

    [Authorize]
    [HttpPost("people/{personId:int}/candidacies")]
    public async Task<IActionResult> AddCandidacy(
        int personId, AddCandidacyBody body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new AddElectionCandidacyCommand(
            personId, body.ElectionId, body.Status, body.PartyId, body.CoalitionId), cancellationToken)));

    [Authorize]
    [HttpPost("people/{personId:int}/biography")]
    public async Task<IActionResult> AddBiography(
        int personId, AddBiographyBody body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new AddBiographySectionCommand(
            personId, body.Section, body.Content, body.SourceReference), cancellationToken)));

    [Authorize]
    [HttpPost("people/{personId:int}/positions")]
    public async Task<IActionResult> AddPosition(
        int personId, AddPositionBody body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new AddPoliticalPositionCommand(
            personId, body.Position, body.DeclaredAt, body.Statement, body.SourceReference), cancellationToken)));

    [Authorize]
    [HttpPost("parties/{partyId:int}/history")]
    public async Task<IActionResult> AddPartyHistory(
        int partyId, RegisterPartyHistoryCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            command with { PartyId = partyId }, cancellationToken)));

    [Authorize]
    [HttpPost("coalitions")]
    public async Task<IActionResult> RegisterCoalition(
        RegisterCoalitionCommand command, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(command, cancellationToken)));

    public sealed record AddMandateBody(
        string Office, DateTime? StartedAt, DateTime? EndedAt,
        string? TerritoryCode, int? ElectionId);
    public sealed record AddMembershipBody(
        int PartyId, DateTime? StartedAt, DateTime? EndedAt, string? Role);
    public sealed record AddCandidacyBody(
        int ElectionId, string Status, int? PartyId, int? CoalitionId);
    public sealed record AddBiographyBody(string Section, string Content, string? SourceReference);
    public sealed record AddPositionBody(
        string Position, DateTime? DeclaredAt, string? Statement, string? SourceReference);
}
