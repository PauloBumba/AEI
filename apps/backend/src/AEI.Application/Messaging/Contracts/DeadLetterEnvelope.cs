namespace AEI.Application.Messaging.Contracts;

/// <summary>
/// Mensagem morta — publicada na DLQ `aei.dlq.&lt;fila&gt;` quando uma
/// task falha depois dos retries (EVENT_DRIVEN_ARCHITECTURE §4:
/// "schema inválido → DLQ + métrica + alerta; nunca bloquear a fila").
/// PayloadJson guarda a mensagem original serializada para replay
/// manual; Error resume a exceção final.
/// </summary>
public sealed record DeadLetterEnvelope
{
    public string? EventId { get; init; }
    public string EventType { get; init; } = "message.dead_lettered";
    public string EventVersion { get; init; } = "1.0";
    public DateTime OccurredAt { get; init; }
    public string? CorrelationId { get; init; }
    public string Queue { get; init; } = "";
    public string MessageType { get; init; } = "";
    public string? Error { get; init; }
    public string? PayloadJson { get; init; }
}
