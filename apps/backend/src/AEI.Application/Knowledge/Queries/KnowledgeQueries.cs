using AEI.Application.Common;
using AEI.Application.Knowledge.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Knowledge;
using MediatR;

namespace AEI.Application.Knowledge.Queries;

// ===== DTOs =====

public sealed record DocumentDto(
    int Id, string Title, string? DocumentType, string? Description,
    string? SourceName, string? SourceKind, DateTime CreatedAt,
    int VersionsCount);

public sealed record DocumentVersionDto(
    int Id, int Version, string? StorageReference, string? ContentHash,
    DateTime CreatedAt);

/// <summary>Detalhe do documento com as suas versões imutáveis.</summary>
public sealed record DocumentDetailDto(
    int Id, string Title, string? DocumentType, string? Description,
    string? SourceName, string? SourceKind, DateTime CreatedAt,
    IReadOnlyList<DocumentVersionDto> Versions);

public sealed record DataSourceDto(
    int Id, string Name, string Kind, string? Url,
    string? ReliabilityNote, bool Active);

/// <summary>
/// Claim com a fonte resolvida — toda afirmação tem proveniência
/// (DOMAIN_MODEL.md §4/§8). VerificationStatus:
/// unverified|verified|disputed|rejected.
/// </summary>
public sealed record SourceClaimDto(
    int Id, string SourceName, string? SourceKind, string Claim,
    string? EntityType, string? EntityReference, string? TerritoryCode,
    string VerificationStatus, string? SourceReference, DateTime CollectedAt);

public sealed record ExtractionDto(
    int Id, int DocumentVersionId, int DocumentId, string ExtractionType,
    string? ModelVersion, DateTime ExtractedAt);

public sealed record ValidationRecordDto(
    int Id, string EntityType, int EntityId, string Status,
    string? Reviewer, string? Notes, DateTime ReviewedAt);

public sealed record DocumentSourceDto(
    int Id, int DocumentId, string DocumentTitle,
    int SourceId, string SourceName, string? SourceKind);

public sealed record SourceAccessPolicyDto(
    int Id, int SourceId, string SourceName, string Policy,
    string? TermsNote, DateTime? ReviewedAt);

public sealed record SourceCollectionDto(
    int Id, int SourceId, string SourceName, DateTime StartedAt,
    DateTime? FinishedAt, int ItemsCollected, string? Status, string? Error);

public sealed record SourceUpdateHistoryDto(
    int Id, int SourceId, string SourceName, string ChangeType,
    string? Notes, DateTime At);

// ===== Queries =====

/// <summary>Catálogo de documentos da base de conhecimento.</summary>
public sealed record GetDocumentsQuery(
    string? DocumentType = null, int? SourceId = null, int Take = 50)
    : BaseQuery<IReadOnlyList<DocumentDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(10);
}

/// <summary>Documento por id com versões; null = não existe (404 honesto).</summary>
public sealed record GetDocumentQuery(int Id) : BaseQuery<DocumentDetailDto?>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(10);
}

/// <summary>Catálogo de fontes de dados (DataSources).</summary>
public sealed record GetDataSourcesQuery(bool? Active = null)
    : BaseQuery<IReadOnlyList<DataSourceDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(15);
}

/// <summary>Afirmações com proveniência, mais recentes primeiro.</summary>
public sealed record GetSourceClaimsQuery(
    string? EntityType = null, string? EntityReference = null,
    string? VerificationStatus = null, int Take = 50)
    : BaseQuery<IReadOnlyList<SourceClaimDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(5);
}

/// <summary>Extrações sobre versões de documentos (pipeline documental).</summary>
public sealed record GetExtractionsQuery(
    int? DocumentVersionId = null, string? ExtractionType = null, int Take = 50)
    : BaseQuery<IReadOnlyList<ExtractionDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(5);
}

/// <summary>
/// Fila de validação humana — pendências de revisão de claims,
/// extrações, publicações e resultados. Restrita a Admin|Operator:
/// é a caixa de entrada da equipa editorial, não leitura pública.
/// </summary>
public sealed record GetValidationRecordsQuery(
    string? EntityType = null, string? Status = null, int Take = 50)
    : BaseQuery<IReadOnlyList<ValidationRecordDto>>, IAuthorizedRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(1);
}

/// <summary>Vínculos documento ↔ fonte (proveniência múltipla).</summary>
public sealed record GetDocumentSourcesQuery(
    int? DocumentId = null, int? SourceId = null, int Take = 100)
    : BaseQuery<IReadOnlyList<DocumentSourceDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(10);
}

/// <summary>Políticas de acesso das fontes — transparência pública.</summary>
public sealed record GetSourcePoliciesQuery(int? SourceId = null)
    : BaseQuery<IReadOnlyList<SourceAccessPolicyDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(15);
}

/// <summary>Execuções de coleta por fonte — auditoria do pipeline documental.</summary>
public sealed record GetSourceCollectionsQuery(int? SourceId = null, int Take = 50)
    : BaseQuery<IReadOnlyList<SourceCollectionDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(5);
}

/// <summary>Histórico de alterações do catálogo de fontes.</summary>
public sealed record GetSourceHistoryQuery(int? SourceId = null, int Take = 100)
    : BaseQuery<IReadOnlyList<SourceUpdateHistoryDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["knowledge"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(5);
}

// ===== Handlers =====

public sealed class GetDocumentsQueryHandler(IDocumentRepository repo)
    : IRequestHandler<GetDocumentsQuery, IReadOnlyList<DocumentDto>>
{
    public async Task<IReadOnlyList<DocumentDto>> Handle(
        GetDocumentsQuery request, CancellationToken cancellationToken)
    {
        var docs = await repo.GetDocumentsAsync(
            request.DocumentType, request.SourceId,
            Math.Clamp(request.Take, 1, 200), cancellationToken);

        return docs.Select(d => new DocumentDto(
            d.Id, d.Title, d.DocumentType, d.Description,
            d.Source?.Name, d.Source?.Kind, d.CreatedAt,
            d.Versions.Count)).ToList();
    }
}

public sealed class GetDocumentQueryHandler(IDocumentRepository repo)
    : IRequestHandler<GetDocumentQuery, DocumentDetailDto?>
{
    public async Task<DocumentDetailDto?> Handle(
        GetDocumentQuery request, CancellationToken cancellationToken)
    {
        var doc = await repo.GetDocumentAsync(request.Id, cancellationToken);
        if (doc == null) return null;

        return new DocumentDetailDto(
            doc.Id, doc.Title, doc.DocumentType, doc.Description,
            doc.Source?.Name, doc.Source?.Kind, doc.CreatedAt,
            doc.Versions
                .OrderByDescending(v => v.Version)
                .Select(v => new DocumentVersionDto(
                    v.Id, v.Version, v.StorageReference, v.ContentHash, v.CreatedAt))
                .ToList());
    }
}

public sealed class GetDataSourcesQueryHandler(IDataSourceRepository repo)
    : IRequestHandler<GetDataSourcesQuery, IReadOnlyList<DataSourceDto>>
{
    public async Task<IReadOnlyList<DataSourceDto>> Handle(
        GetDataSourcesQuery request, CancellationToken cancellationToken)
    {
        var sources = await repo.GetSourcesAsync(request.Active, cancellationToken);
        return sources.Select(s => new DataSourceDto(
            s.Id, s.Name, s.Kind, s.Url, s.ReliabilityNote, s.Active)).ToList();
    }
}

public sealed class GetSourceClaimsQueryHandler(ISourceClaimRepository repo)
    : IRequestHandler<GetSourceClaimsQuery, IReadOnlyList<SourceClaimDto>>
{
    public async Task<IReadOnlyList<SourceClaimDto>> Handle(
        GetSourceClaimsQuery request, CancellationToken cancellationToken)
    {
        var claims = await repo.GetClaimsAsync(
            request.EntityType, request.EntityReference,
            request.VerificationStatus,
            Math.Clamp(request.Take, 1, 200), cancellationToken);

        return claims.Select(c => new SourceClaimDto(
            c.Id, c.Source?.Name ?? "desconhecida", c.Source?.Kind, c.Claim,
            c.EntityType, c.EntityReference, c.TerritoryCode,
            c.VerificationStatus, c.SourceReference, c.CollectedAt)).ToList();
    }
}

public sealed class GetExtractionsQueryHandler(IExtractionRepository repo)
    : IRequestHandler<GetExtractionsQuery, IReadOnlyList<ExtractionDto>>
{
    public async Task<IReadOnlyList<ExtractionDto>> Handle(
        GetExtractionsQuery request, CancellationToken cancellationToken)
    {
        var extractions = await repo.GetExtractionsAsync(
            request.DocumentVersionId, request.ExtractionType,
            Math.Clamp(request.Take, 1, 200), cancellationToken);

        return extractions.Select(e => new ExtractionDto(
            e.Id, e.DocumentVersionId, e.Version?.DocumentId ?? 0,
            e.ExtractionType, e.ModelVersion, e.ExtractedAt)).ToList();
    }
}

public sealed class GetValidationRecordsQueryHandler(IValidationRecordRepository repo)
    : IRequestHandler<GetValidationRecordsQuery, IReadOnlyList<ValidationRecordDto>>
{
    public async Task<IReadOnlyList<ValidationRecordDto>> Handle(
        GetValidationRecordsQuery request, CancellationToken cancellationToken)
    {
        var records = await repo.GetValidationsAsync(
            request.EntityType, request.Status,
            Math.Clamp(request.Take, 1, 200), cancellationToken);

        return records.Select(v => new ValidationRecordDto(
            v.Id, v.EntityType, v.EntityId, v.Status,
            v.Reviewer, v.Notes, v.ReviewedAt)).ToList();
    }
}

public sealed class GetDocumentSourcesQueryHandler(IDocumentSourceRepository repo)
    : IRequestHandler<GetDocumentSourcesQuery, IReadOnlyList<DocumentSourceDto>>
{
    public async Task<IReadOnlyList<DocumentSourceDto>> Handle(
        GetDocumentSourcesQuery request, CancellationToken cancellationToken)
    {
        var links = await repo.GetDocumentSourcesAsync(
            request.DocumentId, request.SourceId,
            Math.Clamp(request.Take, 1, 500), cancellationToken);

        return links.Select(l => new DocumentSourceDto(
            l.Id, l.DocumentId, l.Document?.Title ?? "",
            l.SourceId, l.Source?.Name ?? "desconhecida", l.Source?.Kind)).ToList();
    }
}

public sealed class GetSourcePoliciesQueryHandler(ISourceAccessPolicyRepository repo)
    : IRequestHandler<GetSourcePoliciesQuery, IReadOnlyList<SourceAccessPolicyDto>>
{
    public async Task<IReadOnlyList<SourceAccessPolicyDto>> Handle(
        GetSourcePoliciesQuery request, CancellationToken cancellationToken)
    {
        var policies = await repo.GetPoliciesAsync(request.SourceId, cancellationToken);
        return policies.Select(p => new SourceAccessPolicyDto(
            p.Id, p.SourceId, p.Source?.Name ?? "desconhecida",
            p.Policy, p.TermsNote, p.ReviewedAt)).ToList();
    }
}

public sealed class GetSourceCollectionsQueryHandler(ISourceCollectionRepository repo)
    : IRequestHandler<GetSourceCollectionsQuery, IReadOnlyList<SourceCollectionDto>>
{
    public async Task<IReadOnlyList<SourceCollectionDto>> Handle(
        GetSourceCollectionsQuery request, CancellationToken cancellationToken)
    {
        var runs = await repo.GetCollectionsAsync(
            request.SourceId, Math.Clamp(request.Take, 1, 200), cancellationToken);

        return runs.Select(r => new SourceCollectionDto(
            r.Id, r.SourceId, r.Source?.Name ?? "desconhecida",
            r.StartedAt, r.FinishedAt, r.ItemsCollected, r.Status, r.Error)).ToList();
    }
}

public sealed class GetSourceHistoryQueryHandler(ISourceUpdateHistoryRepository repo)
    : IRequestHandler<GetSourceHistoryQuery, IReadOnlyList<SourceUpdateHistoryDto>>
{
    public async Task<IReadOnlyList<SourceUpdateHistoryDto>> Handle(
        GetSourceHistoryQuery request, CancellationToken cancellationToken)
    {
        var history = await repo.GetHistoryAsync(
            request.SourceId, Math.Clamp(request.Take, 1, 500), cancellationToken);

        return history.Select(h => new SourceUpdateHistoryDto(
            h.Id, h.SourceId, h.Source?.Name ?? "desconhecida",
            h.ChangeType, h.Notes, h.At)).ToList();
    }
}
