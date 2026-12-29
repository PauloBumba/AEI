namespace AEI.Domain.Governance;

/// <summary>
/// Estado de publicação de um registo — máquina de estados
/// draft→review→published|archived (DOMAIN_MODEL.md §7). Cada mudança
/// é um novo registo datado com o autor; histórico preservado.
/// </summary>
public class PublicationStatusRecord
{
    public int Id { get; private set; }
    public string EntityType { get; private set; } = "";
    public int EntityId { get; private set; }
    public string Status { get; private set; } = "draft"; // draft|review|published|archived
    public string? ChangedBy { get; private set; }
    public DateTime ChangedAt { get; private set; }

    private PublicationStatusRecord() { }

    public PublicationStatusRecord(string entityType, int entityId, string status,
        DateTime changedAt, string? changedBy = null)
    {
        EntityType = entityType;
        EntityId = entityId;
        Status = status;
        ChangedAt = changedAt;
        ChangedBy = changedBy;
    }
}
