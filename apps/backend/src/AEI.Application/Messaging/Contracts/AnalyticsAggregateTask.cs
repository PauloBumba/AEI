namespace AEI.Application.Messaging.Contracts;

/// <summary>
/// Task `aei.analytics.aggregate` — pedido de recomputar os
/// AttentionMetric de uma janela temporal (EVENT_DRIVEN_
/// ARCHITECTURE §3, "Worker analytics"). A janela é canónica: a
/// task carrega exactamente [WindowStart, WindowEnd) que será
/// apagada e reconstruída (métricas derivadas — recompute seguro).
/// </summary>
public sealed record AnalyticsAggregateTask
{
    public Guid TaskId { get; init; } = Guid.NewGuid();
    public DateTime WindowStart { get; init; }
    public DateTime WindowEnd { get; init; }
    public string? CorrelationId { get; init; }
}
