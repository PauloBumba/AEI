using AEI.Domain.Common;
using AEI.Domain.Common.Entities;

namespace AEI.Domain.Entities;

/// <summary>
/// Inbox do consumer: unicidade em (EventId, Consumer) garante idempotência
/// — uma mensagem entregue duas vezes (requeue, retry, DLQ replay) só é
/// processada uma vez por consumer.
/// </summary>
public class ProcessedMessage : Entity
{
    public Guid EventId { get; private set; }
    public string Consumer { get; private set; } = string.Empty;
    public DateTime ProcessedAt { get; private set; }

    private ProcessedMessage() { }

    public ProcessedMessage(Guid eventId, string consumer)
    {
        EventId = eventId;
        Consumer = consumer;
        ProcessedAt = AppTimeProvider.Current.GetUtcNow().UtcDateTime;
    }
}
