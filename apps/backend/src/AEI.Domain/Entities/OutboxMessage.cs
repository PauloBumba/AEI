using AEI.Domain.Common;
using AEI.Domain.Common.Entities;

namespace AEI.Domain.Entities;

/// <summary>
/// Mensagem do Outbox (ADR: eventos de integração persistidos na mesma
/// transação dos dados de negócio — nunca "DB commit → broker" sem garantia).
/// O dispatcher publica depois; RetryCount/MaxRetries alimentam a DLQ lógica.
/// </summary>
public class OutboxMessage : Entity
{
    public string EventType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;

    /// <summary>
    /// A requisição que originou o evento — sem gravar aqui, o rastro morre
    /// entre a API e o worker.
    /// </summary>
    public string? CorrelationId { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public string? Error { get; private set; }
    public int RetryCount { get; private set; }
    public int MaxRetries { get; private set; }

    private OutboxMessage() { }

    public OutboxMessage(
        string eventType,
        string payload,
        DateTime occurredAt,
        int maxRetries = 5,
        string? correlationId = null)
    {
        EventType = eventType;
        Payload = payload;
        OccurredAt = occurredAt;
        CorrelationId = correlationId;
        MaxRetries = maxRetries;
        RetryCount = 0;
    }

    public void MarkProcessed()
    {
        ProcessedAt = AppTimeProvider.Current.GetUtcNow().UtcDateTime;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        Error = error;
        RetryCount++;
    }

    public bool ShouldRetry => RetryCount < MaxRetries;
}
