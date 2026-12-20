namespace AEI.Api.Messaging;

public record DemoEventMessage
{
    public Guid EventId { get; init; }
    public string EventType { get; init; } = "Demo.Event.v1";
    public string EventVersion { get; init; } = "1.0";
    public DateTime OccurredAt { get; init; }
    public Guid CorrelationId { get; init; }
    public string Payload { get; init; } = "";
}
