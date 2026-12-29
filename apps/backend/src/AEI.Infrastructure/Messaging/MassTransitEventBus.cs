using AEI.Application.Common.Interfaces;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// Adapter MassTransit do IEventBus — substitui o LoggingEventBus
/// quando o broker está configurado (Messaging:Enabled). Publica no
/// RabbitMQ via IPublishEndpoint; o CorrelationId do outbox propaga-se
/// como header para o consumer correlacionar fim-a-fim.
/// </summary>
public sealed class MassTransitEventBus(
    IPublishEndpoint endpoint,
    ILogger<MassTransitEventBus> logger) : IEventBus
{
    public async Task PublishAsync(
        object message, Type messageType, CancellationToken cancellationToken = default,
        string? correlationId = null)
    {
        IPipe<PublishContext>? pipe = null;
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            var cid = correlationId;
            pipe = Pipe.Execute<PublishContext>(ctx => ctx.Headers.Set("CorrelationId", cid));
        }

        await endpoint.Publish(message, pipe, cancellationToken);
        logger.LogDebug("EventBus (MassTransit): {EventType} publicado. CorrelationId={CorrelationId}",
            messageType.Name, correlationId);
    }
}
