using MassTransit;

namespace AEI.Api.Messaging;

public class DemoEventConsumer(ILogger<DemoEventConsumer> logger) : IConsumer<DemoEventMessage>
{
    public Task Consume(ConsumeContext<DemoEventMessage> context)
    {
        var msg = context.Message;
        logger.LogInformation("DemoEvent consumed via Kafka: {EventId} corr={CorrelationId}",
            msg.EventId, msg.CorrelationId);
        return Task.CompletedTask;
    }
}
