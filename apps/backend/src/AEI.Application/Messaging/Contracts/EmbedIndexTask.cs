namespace AEI.Application.Messaging.Contracts;

/// <summary>
/// Task `aei.embed.index` — pedido de embedding semântico de um owner
/// (EVENT_DRIVEN_ARCHITECTURE §3, "Worker IA"). OwnerType:
/// document|publication — o worker carrega o texto do owner, chama
/// IAiGateway.EmbedAsync e grava TextEmbedding (dedup por owner).
/// TaskId alimenta a idempotência Inbox; CorrelationId propaga o
/// fluxo fim-a-fim (§4).
/// </summary>
public sealed record EmbedIndexTask
{
    public const string Document = "document";
    public const string Publication = "publication";

    public Guid TaskId { get; init; } = Guid.NewGuid();
    public string OwnerType { get; init; } = "";
    public int OwnerId { get; init; }
    public string? CorrelationId { get; init; }
}
