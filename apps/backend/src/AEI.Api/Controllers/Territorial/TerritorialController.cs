using AEI.Api.Controllers;
using AEI.Application.Territorial.Commands;
using AEI.Application.Territorial.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Territorial;

/// <summary>
/// Geografia histórica — unidades, vigências e correspondências
/// (DOMAIN_MODEL.md §5). Leitura pública. Regra: a geografia de um
/// resultado é a da TerritoryVersion vigente na data da eleição.
/// </summary>
[Route("api/v1/territory")]
[EnableRateLimiting("public")]
public sealed class TerritorialController(IMediator mediator) : BaseController
{
    [HttpGet("units")]
    public async Task<IActionResult> Units(
        [FromQuery] string? level, [FromQuery] int? parentId,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetGeographicUnitsQuery(level, parentId), cancellationToken)));

    [HttpGet("versions")]
    public async Task<IActionResult> Versions(
        [FromQuery] int? unitId, [FromQuery] DateTime? validAt,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetTerritoryVersionsQuery(unitId, validAt), cancellationToken)));

    [HttpGet("mappings")]
    public async Task<IActionResult> Mappings(
        [FromQuery] string? fromCode, [FromQuery] string? toCode,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetTerritorialMappingsQuery(fromCode, toCode), cancellationToken)));

    /// <summary>Regista unidade geográfica — Admin|Operator, auditado.</summary>
    [HttpPost("units")]
    public async Task<IActionResult> RegisterUnit(
        [FromBody] RegisterUnitRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RegisterGeographicUnitCommand(
            body.Code, body.Name, body.Level, body.ParentId), cancellationToken)));

    /// <summary>Abre vigência territorial (sem sobreposição) — Admin|Operator.</summary>
    [HttpPost("versions")]
    public async Task<IActionResult> RegisterVersion(
        [FromBody] RegisterVersionRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RegisterTerritoryVersionCommand(
            body.UnitId, body.ValidFrom, body.ValidTo,
            body.GeometryReference, body.SourceReference), cancellationToken)));

    /// <summary>Fecha a vigência aberta da unidade — Admin|Operator.</summary>
    [HttpPost("versions/{unitId:int}/close")]
    public async Task<IActionResult> CloseVersion(
        int unitId, [FromBody] CloseVersionRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new CloseTerritoryVersionCommand(unitId, body.ValidTo), cancellationToken)));

    /// <summary>Regista correspondência entre códigos de épocas — Admin|Operator.</summary>
    [HttpPost("mappings")]
    public async Task<IActionResult> RegisterMapping(
        [FromBody] RegisterMappingRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RegisterTerritorialMappingCommand(
            body.FromCode, body.ToCode, body.MappingType,
            body.EffectiveFrom, body.SourceReference), cancellationToken)));

    public sealed record RegisterUnitRequest(
        string Code, string Name, string Level, int? ParentId);

    public sealed record RegisterVersionRequest(
        int UnitId, DateTime ValidFrom, DateTime? ValidTo,
        string? GeometryReference, string? SourceReference);

    public sealed record CloseVersionRequest(DateTime ValidTo);

    public sealed record RegisterMappingRequest(
        string FromCode, string ToCode, string MappingType,
        DateTime EffectiveFrom, string? SourceReference);
}
