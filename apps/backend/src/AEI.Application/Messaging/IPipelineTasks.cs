namespace AEI.Application.Messaging;

/// <summary>
/// Porta de saída para as task queues RabbitMQ — os producers
/// (consumers Kafka, domain events) enfileiram trabalho para os
/// workers sem conhecer o broker. Sem `Messaging:Enabled` fica a
/// implementação nula (log) — dev e testes não precisam de RabbitMQ.
/// </summary>
public interface IPipelineTasks
{
    /// <summary>Enfileira validação automática de uma publicação ingerida.</summary>
    Task EnqueuePublicationValidationAsync(
        int publicationId, string? correlationId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Enfileira resolução territorial (MentionTerritoryLink) de uma publicação.</summary>
    Task EnqueueTerritoryResolutionAsync(
        int publicationId, string? correlationId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Enfileira recomputo dos AttentionMetric de uma janela [start, end).</summary>
    Task EnqueueAttentionAggregationAsync(
        DateTime windowStart, DateTime windowEnd,
        string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enfileira análise NLP de uma publicação. analysisType:
    /// entities|sentiment|topics (NlpAnalyzeTask) — roteia para a
    /// fila `aei.nlp.&lt;tipo&gt;` correspondente.
    /// </summary>
    Task EnqueueNlpAnalysisAsync(
        int publicationId, string analysisType,
        string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enfileira indexação de embedding de um owner
    /// (EmbedIndexTask.OwnerType: document|publication).
    /// </summary>
    Task EnqueueEmbedIndexAsync(
        string ownerType, int ownerId,
        string? correlationId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enfileira execução do modelo preditivo para uma eleição
    /// (PredictRunTask.ElectionYear — ex.: 2027).
    /// </summary>
    Task EnqueuePredictionRunAsync(
        int electionYear, string? correlationId = null,
        CancellationToken cancellationToken = default);
}
