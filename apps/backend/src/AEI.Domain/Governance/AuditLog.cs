namespace AEI.Domain.Governance;

/// <summary>
/// Registo de auditoria imutável — quem, o quê, quando, antes/depois
/// (DOMAIN_MODEL.md §7). Antes/depois em JSON; nunca UPDATE/DELETE.
/// </summary>
public class AuditLog
{
    public int Id { get; private set; }
    public string Actor { get; private set; } = ""; // user|system|collector
    public string Action { get; private set; } = ""; // create|update|delete|publish|import
    public string EntityType { get; private set; } = "";
    public int? EntityId { get; private set; }
    public string? BeforeJson { get; private set; }
    public string? AfterJson { get; private set; }
    public DateTime At { get; private set; }

    private AuditLog() { }

    public AuditLog(string actor, string action, string entityType,
        DateTime at, int? entityId = null,
        string? beforeJson = null, string? afterJson = null)
    {
        Actor = actor;
        Action = action;
        EntityType = entityType;
        At = at;
        EntityId = entityId;
        BeforeJson = beforeJson;
        AfterJson = afterJson;
    }
}
