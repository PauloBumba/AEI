namespace AEI.Application.Messaging.Contracts;

/// <summary>
/// Task das filas `aei.nlp.*` — pedido de análise de conteúdo de uma
/// publicação (EVENT_DRIVEN_ARCHITECTURE §3, "Worker IA").
/// AnalysisType: entities|sentiment|topics — a fila determina a fila,
/// o tipo determina a análise. TaskId alimenta a idempotência Inbox;
/// CorrelationId propaga o fluxo fim-a-fim (§4).
/// </summary>
public sealed record NlpAnalyzeTask
{
    public const string Entities = "entities";
    public const string Sentiment = "sentiment";
    public const string Topics = "topics";

    public Guid TaskId { get; init; } = Guid.NewGuid();
    public int PublicationId { get; init; }
    public string AnalysisType { get; init; } = "";
    public string? CorrelationId { get; init; }
}
