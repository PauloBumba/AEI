namespace AEI.Application.Messaging.Contracts;

/// <summary>
/// Task `aei.predict.run` — execução de um modelo preditivo
/// (EVENT_DRIVEN_ARCHITECTURE §3, "Worker analytics"). O worker
/// corre a metodologia versionada do PredictionModel
/// (aei-attention-v0) e grava PredictionRun + Estimates + Scenarios
/// — append-only, sempre com incerteza declarada (ADR 0009).
/// TaskId alimenta a idempotência Inbox; CorrelationId propaga o
/// fluxo fim-a-fim (§4).
/// </summary>
public sealed record PredictRunTask
{
    public Guid TaskId { get; init; } = Guid.NewGuid();
    /// <summary>Ano da eleição alvo (ex.: 2027).</summary>
    public int ElectionYear { get; init; } = 2027;
    public string? CorrelationId { get; init; }
}
