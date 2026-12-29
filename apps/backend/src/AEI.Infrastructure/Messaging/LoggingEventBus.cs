using AEI.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// Implementação transitória do IEventBus: regista o evento no log.
/// O adapter MassTransit/RabbitMQ entra com o primeiro consumer real —
/// o AEI já tem broker no compose. O Outbox garante a persistência; o
/// transporte é substituível.
/// </summary>
public sealed class LoggingEventBus(ILogger<LoggingEventBus> logger) : IEventBus
{
    public Task PublishAsync(object message, Type messageType, CancellationToken cancellationToken = default, string? correlationId = null)
    {
        logger.LogInformation(
            "EventBus (transitório): {EventType} publicado. CorrelationId={CorrelationId}",
            messageType.Name, correlationId);
        return Task.CompletedTask;
    }
}
