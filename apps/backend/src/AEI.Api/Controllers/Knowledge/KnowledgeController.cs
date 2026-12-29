using AEI.Api.Controllers;
using AEI.Application.Knowledge.Commands;
using AEI.Application.Knowledge.Queries;
using AEI.BuildingBlocks.Application.Response;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AEI.Api.Controllers.Knowledge;

/// <summary>
/// Base de conhecimento — documentos, fontes e afirmações com
/// proveniência (DOMAIN_MODEL.md §4). Leitura pública; toda afirmação
/// carrega a fonte que a sustenta.
/// </summary>
[Route("api/v1")]
[EnableRateLimiting("public")]
public sealed class KnowledgeController(IMediator mediator) : BaseController
{
    [HttpGet("documents")]
    public async Task<IActionResult> Documents(
        [FromQuery] string? documentType, [FromQuery] int? sourceId,
        [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetDocumentsQuery(documentType, sourceId, take), cancellationToken)));

    [HttpGet("documents/{id:int}")]
    public async Task<IActionResult> Document(int id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetDocumentQuery(id), cancellationToken);
        return result is null
            ? NotFound(ApiResponse.Fail(["Documento não encontrado."]))
            : Ok(ApiResponse.Ok(result));
    }

    [HttpGet("sources")]
    public async Task<IActionResult> Sources(
        [FromQuery] bool? active, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetDataSourcesQuery(active), cancellationToken)));

    /// <summary>Regista fonte no catálogo — Admin|Operator, auditado.</summary>
    [HttpPost("sources")]
    public async Task<IActionResult> RegisterSource(
        [FromBody] RegisterDataSourceRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RegisterDataSourceCommand(
            body.Name, body.Kind, body.Url, body.ReliabilityNote, body.Active),
            cancellationToken)));

    /// <summary>Actualiza fonte do catálogo — Admin|Operator.</summary>
    [HttpPut("sources/{id:int}")]
    public async Task<IActionResult> UpdateSource(
        int id, [FromBody] UpdateDataSourceRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new UpdateDataSourceCommand(
            id, body.Name, body.Kind, body.Url, body.ReliabilityNote, body.Active),
            cancellationToken)));

    /// <summary>Política de acesso da fonte (upsert) — Admin|Operator.</summary>
    [HttpPut("sources/{id:int}/policy")]
    public async Task<IActionResult> SetSourcePolicy(
        int id, [FromBody] SetSourcePolicyRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new SetSourceAccessPolicyCommand(
            id, body.Policy, body.TermsNote), cancellationToken)));

    /// <summary>Regista execução de coleta da fonte — Admin|Operator.</summary>
    [HttpPost("sources/{id:int}/collections")]
    public async Task<IActionResult> RecordCollection(
        int id, [FromBody] RecordCollectionRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RecordSourceCollectionCommand(
            id, body.Status, body.ItemsCollected, body.FinishedAt, body.Error),
            cancellationToken)));

    /// <summary>Regista entrada manual no histórico da fonte — Admin|Operator.</summary>
    [HttpPost("sources/{id:int}/history")]
    public async Task<IActionResult> RecordHistory(
        int id, [FromBody] RecordHistoryRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RecordSourceHistoryCommand(
            id, body.ChangeType, body.Notes), cancellationToken)));

    public sealed record RegisterDataSourceRequest(
        string Name, string Kind, string? Url, string? ReliabilityNote,
        bool Active = true);

    public sealed record UpdateDataSourceRequest(
        string? Name, string? Kind, string? Url, string? ReliabilityNote,
        bool Active = true);

    public sealed record SetSourcePolicyRequest(string Policy, string? TermsNote);

    public sealed record RecordCollectionRequest(
        string? Status, int ItemsCollected, DateTime? FinishedAt, string? Error);

    public sealed record RecordHistoryRequest(string ChangeType, string? Notes);

    /// <summary>Regista extracção de uma versão de documento — Admin|Operator.</summary>
    [HttpPost("extractions")]
    public async Task<IActionResult> RecordExtraction(
        [FromBody] RecordExtractionRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RecordExtractionCommand(
            body.DocumentVersionId, body.ExtractionType,
            body.ResultJson, body.ModelVersion), cancellationToken)));

    public sealed record RecordExtractionRequest(
        int DocumentVersionId, string ExtractionType,
        string? ResultJson, string? ModelVersion);

    [HttpGet("claims")]
    public async Task<IActionResult> Claims(
        [FromQuery] string? entityType, [FromQuery] string? entityReference,
        [FromQuery] string? verificationStatus, [FromQuery] int take,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetSourceClaimsQuery(entityType, entityReference, verificationStatus, take),
            cancellationToken)));

    [HttpGet("extractions")]
    public async Task<IActionResult> Extractions(
        [FromQuery] int? documentVersionId, [FromQuery] string? extractionType,
        [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetExtractionsQuery(documentVersionId, extractionType, take), cancellationToken)));

    /// <summary>Fila de validação humana — Admin|Operator (IAuthorizedRequest).</summary>
    [HttpGet("validations")]
    public async Task<IActionResult> Validations(
        [FromQuery] string? entityType, [FromQuery] string? status,
        [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetValidationRecordsQuery(entityType, status, take), cancellationToken)));

    /// <summary>Regista documento + v1 — Admin|Operator, auditado.</summary>
    [HttpPost("documents")]
    public async Task<IActionResult> RegisterDocument(
        [FromBody] RegisterDocumentRequest body, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new RegisterDocumentCommand(
            body.Title, body.DocumentType, body.Description, body.SourceId,
            body.StorageReference, body.ContentHash), cancellationToken)));

    /// <summary>Nova versão imutável do documento — Admin|Operator.</summary>
    [HttpPost("documents/{id:int}/versions")]
    public async Task<IActionResult> AddDocumentVersion(
        int id, [FromBody] AddDocumentVersionRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(new AddDocumentVersionCommand(
            id, body.StorageReference, body.ContentHash), cancellationToken)));

    public sealed record RegisterDocumentRequest(
        string Title, string? DocumentType, string? Description,
        int? SourceId, string? StorageReference, string? ContentHash);

    public sealed record AddDocumentVersionRequest(
        string? StorageReference, string? ContentHash);

    /// <summary>Decisão do revisor — Admin|Operator; cada decisão auditada.</summary>
    [HttpPost("validations/{id:int}/review")]
    public async Task<IActionResult> ReviewValidation(
        int id, [FromBody] ReviewValidationRequest body,
        CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new ReviewValidationCommand(id, body.Decision, body.Notes), cancellationToken)));

    public sealed record ReviewValidationRequest(string Decision, string? Notes);

    [HttpGet("document-sources")]
    public async Task<IActionResult> DocumentSources(
        [FromQuery] int? documentId, [FromQuery] int? sourceId,
        [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetDocumentSourcesQuery(documentId, sourceId, take), cancellationToken)));

    [HttpGet("source-policies")]
    public async Task<IActionResult> SourcePolicies(
        [FromQuery] int? sourceId, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetSourcePoliciesQuery(sourceId), cancellationToken)));

    [HttpGet("source-collections")]
    public async Task<IActionResult> SourceCollections(
        [FromQuery] int? sourceId, [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetSourceCollectionsQuery(sourceId, take), cancellationToken)));

    [HttpGet("source-history")]
    public async Task<IActionResult> SourceHistory(
        [FromQuery] int? sourceId, [FromQuery] int take, CancellationToken cancellationToken)
        => Ok(ApiResponse.Ok(await mediator.Send(
            new GetSourceHistoryQuery(sourceId, take), cancellationToken)));
}
