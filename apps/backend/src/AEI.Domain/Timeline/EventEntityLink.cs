namespace AEI.Domain.Timeline;

/// <summary>
/// Liga um PoliticalEvent a uma entidade — pessoa, partido, eleição...
/// EntityType + EntityReference são strings canónicas (sem FK polimórfica).
/// Role: participant|speaker|subject|...
/// </summary>
public class EventEntityLink
{
    public int Id { get; private set; }
    public int EventId { get; private set; }
    public PoliticalEvent? Event { get; private set; }
    public string EntityType { get; private set; } = "";
    public string EntityReference { get; private set; } = "";
    public string? Role { get; private set; }

    private EventEntityLink() { }

    public EventEntityLink(int eventId, string entityType,
        string entityReference, string? role = null)
    {
        EventId = eventId;
        EntityType = entityType;
        EntityReference = entityReference;
        Role = role;
    }
}
