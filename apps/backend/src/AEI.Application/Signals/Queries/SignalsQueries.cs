using AEI.Application.Signals.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Signals;
using MediatR;

namespace AEI.Application.Signals.Queries;

// ===== DTOs =====

public sealed record SocialPlatformDto(int Id, string Code, string Name, string? ApiStatus);

public sealed record AttentionMetricDto(
    int Id, string Scope, string? ProvinceCode, string? EntityType,
    string? EntityReference, DateTime WindowStart, DateTime WindowEnd,
    long PublicationsCount, long TotalEngagement, double? SentimentScore);

public sealed record PublicationEntityLinkDto(
    string EntityType, string EntityReference, double? Confidence, string? Method);

public sealed record PublicationAnalysisDto(
    string AnalysisType, double? Confidence, string? ModelVersion, DateTime AnalyzedAt);

public sealed record SocialPublicationDto(
    int Id, int PlatformId, string PlatformCode, string PlatformName,
    string ExternalContentId, string ContentType, string? TextContent, string? OriginalUrl,
    DateTime? PublishedAt, DateTime CollectedAt,
    long? Likes, long? Shares, long? Views, long? Comments,
    string? Language, string? ProvinceGuess, double? TerritoryConfidence,
    bool IsDuplicate,
    IReadOnlyList<PublicationEntityLinkDto> EntityLinks,
    IReadOnlyList<PublicationAnalysisDto> Analyses);

public sealed record CollectionRunDto(
    int Id, int PlatformId, string? PlatformName, string CollectorName,
    DateTime StartedAt, DateTime? FinishedAt, string Status,
    int ItemsCollected, int ItemsRejected, string? Error, string? CorrelationId);

public sealed record MonitorTargetDto(
    int Id, int PlatformId, string PlatformName, string Kind,
    string Reference, string? DisplayName, int? CandidateId, int? PartyId,
    bool Active);

public sealed record PipelineStatusDto(
    long Publications, long Analyses, long EntityLinks,
    IReadOnlyList<CollectionRunDto> RecentRuns);

// ===== Queries =====

/// <summary>Plataformas de sinais com estado de API — cacheável (dado de referência).</summary>
public sealed record GetSocialPlatformsQuery : BaseQuery<IReadOnlyList<SocialPlatformDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["social-platforms"];
}

/// <summary>
/// Métricas de atenção agregadas — janela (dias), escopo e filtros
/// opcionais. Ordenadas por engagement desc; vazio = honesto (sem dados
/// de ingestão ainda), nunca zeros fabricados.
/// </summary>
public sealed record GetAttentionMetricsQuery(
    int Days = 7, string? Scope = null, string? ProvinceCode = null,
    string? EntityType = null, string? EntityReference = null)
    : BaseQuery<IReadOnlyList<AttentionMetricDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["attention-metrics"];
}

/// <summary>
/// Publicações coletadas, mais recentes primeiro, com ligações de
/// entidade e análises de conteúdo. entityType/entityReference filtram
/// por PublicationEntityLink.
/// </summary>
public sealed record GetSocialPublicationsQuery(
    int? PlatformId = null, string? EntityType = null,
    string? EntityReference = null, int Take = 50)
    : BaseQuery<IReadOnlyList<SocialPublicationDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["social-publications"];
}

/// <summary>
/// Alvos monitorizados pelos coletores — o que o observatório observa
/// (transparência: páginas/canais/termos declarados publicamente).
/// </summary>
public sealed record GetMonitorTargetsQuery(
    int? PlatformId = null, string? Kind = null, bool? Active = null)
    : BaseQuery<IReadOnlyList<MonitorTargetDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["monitor-targets"];
}

/// <summary>Estado do pipeline de ingestão para o dashboard.</summary>
public sealed record GetPipelineStatusQuery : BaseQuery<PipelineStatusDto>
{
    public override IReadOnlyCollection<string> CacheTags => ["pipeline-status"];
}

// ===== Handlers =====

public sealed class GetSocialPlatformsQueryHandler(ISocialPlatformRepository repository)
    : IRequestHandler<GetSocialPlatformsQuery, IReadOnlyList<SocialPlatformDto>>
{
    public async Task<IReadOnlyList<SocialPlatformDto>> Handle(
        GetSocialPlatformsQuery request, CancellationToken cancellationToken)
        => (await repository.GetAllAsync(cancellationToken))
            .OrderBy(p => p.Name)
            .Select(p => new SocialPlatformDto(p.Id, p.Code, p.Name, p.ApiStatus))
            .ToList();
}

public sealed class GetAttentionMetricsQueryHandler(IAttentionMetricRepository repository)
    : IRequestHandler<GetAttentionMetricsQuery, IReadOnlyList<AttentionMetricDto>>
{
    public async Task<IReadOnlyList<AttentionMetricDto>> Handle(
        GetAttentionMetricsQuery request, CancellationToken cancellationToken)
    {
        var since = DateTime.UtcNow.AddDays(-Math.Max(request.Days, 1));
        var metrics = await repository.GetMetricsAsync(
            windowStart: since,
            scope: request.Scope,
            provinceCode: request.ProvinceCode,
            entityType: request.EntityType,
            entityReference: request.EntityReference,
            take: 100,
            cancellationToken);

        return metrics
            .OrderByDescending(m => m.TotalEngagement)
            .Select(m => new AttentionMetricDto(m.Id, m.Scope, m.ProvinceCode,
                m.EntityType, m.EntityReference, m.WindowStart, m.WindowEnd,
                m.PublicationsCount, m.TotalEngagement, m.SentimentScore))
            .ToList();
    }
}

public sealed class GetSocialPublicationsQueryHandler(ISocialPublicationRepository repository)
    : IRequestHandler<GetSocialPublicationsQuery, IReadOnlyList<SocialPublicationDto>>
{
    public async Task<IReadOnlyList<SocialPublicationDto>> Handle(
        GetSocialPublicationsQuery request, CancellationToken cancellationToken)
        => (await repository.GetPublicationsAsync(
                request.PlatformId, request.EntityType, request.EntityReference,
                Math.Clamp(request.Take, 1, 200), cancellationToken))
            .Select(Map)
            .ToList();

    private static SocialPublicationDto Map(SocialPublication p) => new(
        p.Id, p.PlatformId, p.Platform?.Code ?? "", p.Platform?.Name ?? "",
        p.ExternalContentId, p.ContentType, p.TextContent, p.OriginalUrl,
        p.PublishedAt, p.CollectedAt,
        p.Likes, p.Shares, p.Views, p.Comments,
        p.Language, p.ProvinceGuess, p.TerritoryConfidence,
        p.IsDuplicate,
        p.EntityLinks
            .OrderByDescending(l => l.Confidence ?? 0)
            .Select(l => new PublicationEntityLinkDto(
                l.EntityType, l.EntityReference, l.Confidence, l.Method))
            .ToList(),
        p.Analyses
            .OrderByDescending(a => a.AnalyzedAt)
            .Select(a => new PublicationAnalysisDto(
                a.AnalysisType, a.Confidence, a.ModelVersion, a.AnalyzedAt))
            .ToList());
}

public sealed class GetMonitorTargetsQueryHandler(IMonitorTargetRepository repository)
    : IRequestHandler<GetMonitorTargetsQuery, IReadOnlyList<MonitorTargetDto>>
{
    public async Task<IReadOnlyList<MonitorTargetDto>> Handle(
        GetMonitorTargetsQuery request, CancellationToken cancellationToken)
        => (await repository.GetTargetsAsync(
                request.PlatformId, request.Kind, request.Active, 200, cancellationToken))
            .OrderBy(t => t.Platform?.Name).ThenBy(t => t.Kind).ThenBy(t => t.Reference)
            .Select(t => new MonitorTargetDto(
                t.Id, t.PlatformId, t.Platform?.Name ?? "",
                t.Kind, t.Reference, t.DisplayName,
                t.CandidateId, t.PartyId, t.Active))
            .ToList();
}

public sealed class GetPipelineStatusQueryHandler(IPipelineStatusRepository repository)
    : IRequestHandler<GetPipelineStatusQuery, PipelineStatusDto>
{
    public async Task<PipelineStatusDto> Handle(
        GetPipelineStatusQuery request, CancellationToken cancellationToken)
    {
        var snapshot = await repository.GetStatusAsync(10, cancellationToken);
        return new PipelineStatusDto(
            snapshot.Publications, snapshot.Analyses, snapshot.EntityLinks,
            snapshot.RecentRuns
                .OrderByDescending(r => r.StartedAt)
                .Select(r => new CollectionRunDto(r.Id, r.PlatformId,
                    r.Platform?.Name, r.CollectorName, r.StartedAt, r.FinishedAt,
                    r.Status, r.ItemsCollected, r.ItemsRejected, r.Error, r.CorrelationId))
                .ToList());
    }
}
