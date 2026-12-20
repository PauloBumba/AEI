using MassTransit;

namespace AEI.Api.Messaging;

public class DemoTaskConsumer(ILogger<DemoTaskConsumer> logger) : IConsumer<DemoTaskMessage>
{
    public Task Consume(ConsumeContext<DemoTaskMessage> context)
    {
        var msg = context.Message;
        logger.LogInformation("DemoTask consumed: {TaskId} corr={CorrelationId} payload={Payload}",
            msg.TaskId, msg.CorrelationId, msg.Payload);
        return Task.CompletedTask;
    }
}
