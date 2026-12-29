using System.Text.Json;
using AEI.Application.Common.Interfaces;
using AEI.BuildingBlocks.Domain;
using AEI.Domain.Common.Events;
using AEI.Domain.Entities;
using AEI.Infrastructure.Services;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging;

/// <summary>
/// Despacha um batch de OutboxMessages pendentes para o IEventBus.
/// Separado do worker para ser testável sem BackgroundService.
/// Convenção: EventType resolve para `AEI.Domain.Events.{EventType}`.
/// </summary>
public sealed class OutboxDispatcher(
    IOutboxRepository repository,
    IEventBus eventBus,
    IUnitOfWork unitOfWork,
    ILogger<OutboxDispatcher> logger)
{
    public async Task<int> DispatchBatchAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        var messages = await repository.GetPendingMessagesAsync(batchSize, cancellationToken);
        var dispatched = 0;

        foreach (var message in messages)
        {
            try
            {
                var eventType = ResolveEventType(message);
                var payload = JsonSerializer.Deserialize(message.Payload, eventType, OutboxJson.Options)
                    ?? throw new InvalidOperationException($"Outbox payload for '{message.EventType}' is empty.");

                await eventBus.PublishAsync(payload, eventType, cancellationToken, message.CorrelationId);
                await repository.MarkAsProcessedAsync(message.Id, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                dispatched++;

                logger.LogInformation(
                    "Outbox message {MessageId} of type {EventType} dispatched.",
                    message.Id,
                    message.EventType);
            }
            catch (Exception exception)
            {
                await repository.MarkAsFailedAsync(message.Id, exception.Message, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                logger.LogWarning(exception,
                    "Outbox message {MessageId} of type {EventType} failed (retry {RetryCount}/{MaxRetries}).",
                    message.Id, message.EventType, message.RetryCount + 1, message.MaxRetries);
            }
        }

        return dispatched;
    }

    private static Type ResolveEventType(OutboxMessage message)
    {
        var eventType = Type.GetType(
            $"AEI.Domain.Events.{message.EventType}, AEI.Domain",
            throwOnError: false);

        return eventType
            ?? throw new InvalidOperationException($"No domain event type registered for '{message.EventType}'.");
    }
}
