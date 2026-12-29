namespace AEI.Application.Messaging.Contracts;

/// <summary>
/// Task `aei.ingest.validate` — pedido de validação/normalização de
/// uma publicação já persistida (EVENT_DRIVEN_ARCHITECTURE §3).
/// TaskId alimenta a idempotência Inbox do consumer; CorrelationId
/// propaga o fluxo fim-a-fim desde o coletor (§4).
/// </summary>
public sealed record PublicationValidateTask
{
    public Guid TaskId { get; init; } = Guid.NewGuid();
    public int PublicationId { get; init; }
    public string? CorrelationId { get; init; }
}
