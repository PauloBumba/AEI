using AEI.Domain.Signals;

namespace AEI.Application.Signals.Ports;

/// <summary>Linha de publicação para agregação de atenção (projecção mínima).</summary>
public sealed record AttentionPublicationRow(int Id, long Engagement);

/// <summary>Ligaçao publicação↔província com evidência (MentionTerritoryLink).</summary>
public sealed record AttentionTerritoryRow(int PublicationId, string ProvinceCode);

/// <summary>Ligação publicação↔entidade (PublicationEntityLink).</summary>
public sealed record AttentionEntityRow(int PublicationId, string EntityType, string EntityReference);

/// <summary>
/// Persistência do worker `aei.analytics.aggregate` — lê as fontes da
/// janela, apaga as métricas da janela e grava o recompute
/// (dados derivados: apagar+reinserir é seguro e idempotente).
/// </summary>
public interface IAnalyticsStore
{
    /// <summary>Publicações cuja data efectiva (PublishedAt ?? CollectedAt) cai em [start, end).</summary>
    Task<List<AttentionPublicationRow>> GetPublicationsAsync(
        DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default);

    Task<List<AttentionTerritoryRow>> GetTerritoryLinksAsync(
        IReadOnlyCollection<int> publicationIds, CancellationToken cancellationToken = default);

    Task<List<AttentionEntityRow>> GetEntityLinksAsync(
        IReadOnlyCollection<int> publicationIds, CancellationToken cancellationToken = default);

    /// <summary>Remove TODOS os AttentionMetric da janela exacta [start, end).</summary>
    Task<int> DeleteMetricsAsync(
        DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default);

    void AddMetrics(IEnumerable<AttentionMetric> metrics);

    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
