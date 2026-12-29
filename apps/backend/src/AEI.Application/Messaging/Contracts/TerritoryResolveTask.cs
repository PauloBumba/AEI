namespace AEI.Application.Messaging.Contracts;

/// <summary>
/// Task `aei.territory.resolve` — pedido de resolução territorial de
/// uma publicação ingerida (EVENT_DRIVEN_ARCHITECTURE §3, "Worker
/// data"). TaskId alimenta a idempotência Inbox; CorrelationId
/// propaga o fluxo fim-a-fim (§4).
/// </summary>
public sealed record TerritoryResolveTask
{
    public Guid TaskId { get; init; } = Guid.NewGuid();
    public int PublicationId { get; init; }
    public string? CorrelationId { get; init; }
}
