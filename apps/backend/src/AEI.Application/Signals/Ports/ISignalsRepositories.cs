using AEI.Domain.Signals;

namespace AEI.Application.Signals.Ports;

public interface ISocialPlatformRepository
{
    Task<IReadOnlyList<SocialPlatform>> GetAllAsync(CancellationToken cancellationToken = default);
}

public interface IAttentionMetricRepository
{
    Task<IReadOnlyList<AttentionMetric>> GetMetricsAsync(
        DateTime? windowStart = null,
        string? scope = null,
        string? provinceCode = null,
        string? entityType = null,
        string? entityReference = null,
        int take = 100,
        CancellationToken cancellationToken = default);
}

public interface ISocialPublicationRepository
{
    Task<IReadOnlyList<SocialPublication>> GetPublicationsAsync(
        int? platformId = null,
        string? entityType = null,
        string? entityReference = null,
        int take = 50,
        CancellationToken cancellationToken = default);
}

public interface IMonitorTargetRepository
{
    Task<IReadOnlyList<MonitorTarget>> GetTargetsAsync(
        int? platformId = null,
        string? kind = null,
        bool? active = null,
        int take = 200,
        CancellationToken cancellationToken = default);

    /// <summary>Alvo tracked para update — null se não existir.</summary>
    Task<MonitorTarget?> FindByIdAsync(
        int id, CancellationToken cancellationToken = default);

    /// <summary>Alvo duplicado na mesma plataforma+kind+reference?</summary>
    Task<bool> ExistsAsync(
        int platformId, string kind, string reference,
        CancellationToken cancellationToken = default);

    void Add(MonitorTarget target);
}

/// <summary>Corridas do pipeline de ingestão — escrita manual/operacional.</summary>
public interface ICollectionRunRepository
{
    /// <summary>Corrida tracked para update — null se não existir.</summary>
    Task<CollectionRun?> FindByIdAsync(
        int id, CancellationToken cancellationToken = default);

    void Add(CollectionRun run);
}

/// <summary>Contadores do pipeline de ingestão + corridas recentes.</summary>
public interface IPipelineStatusRepository
{
    Task<PipelineStatusSnapshot> GetStatusAsync(int recentRuns = 10, CancellationToken cancellationToken = default);
}

public sealed record PipelineStatusSnapshot(
    long Publications,
    long Analyses,
    long EntityLinks,
    IReadOnlyList<CollectionRun> RecentRuns);
