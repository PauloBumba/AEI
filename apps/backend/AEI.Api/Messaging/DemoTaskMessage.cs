namespace AEI.Api.Messaging;

public record DemoTaskMessage
{
    public Guid TaskId { get; init; }
    public string Payload { get; init; } = "";
    public Guid CorrelationId { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
