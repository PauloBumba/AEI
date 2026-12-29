namespace AEI.Application.Messaging;

/// <summary>
/// Task queues RabbitMQ do pipeline (EVENT_DRIVEN_ARCHITECTURE §3) —
/// filas de trabalho para workers especializados. A ingestão Kafka
/// (`aei.social.*`) NÃO entra aqui: é event streaming, não task queue.
/// DLQ por fila: `aei.dlq.&lt;fila&gt;` — mensagens envenenadas após
/// retries nunca bloqueiam a fila (§4).
/// </summary>
public static class TaskQueues
{
    /// <summary>Validar/normalizar publicação — Worker data.</summary>
    public const string IngestValidate = "aei.ingest.validate";

    /// <summary>Identificar entidades — Worker IA.</summary>
    public const string NlpEntities = "aei.nlp.entities";

    /// <summary>Sentimento/posicionamento — Worker IA.</summary>
    public const string NlpSentiment = "aei.nlp.sentiment";

    /// <summary>Classificação temática — Worker IA.</summary>
    public const string NlpTopics = "aei.nlp.topics";

    /// <summary>Embeddings + pgvector — Worker IA.</summary>
    public const string EmbedIndex = "aei.embed.index";

    /// <summary>Geolocalização fundamentada — Worker data.</summary>
    public const string TerritoryResolve = "aei.territory.resolve";

    /// <summary>Agregação de atenção — Worker analytics.</summary>
    public const string AnalyticsAggregate = "aei.analytics.aggregate";

    /// <summary>Execução de modelos preditivos — Worker analytics.</summary>
    public const string PredictRun = "aei.predict.run";

    /// <summary>Fila dead-letter de uma task queue (§4: nunca bloquear).</summary>
    public static string DeadLetterQueue(string queue) => $"aei.dlq.{queue}";
}
