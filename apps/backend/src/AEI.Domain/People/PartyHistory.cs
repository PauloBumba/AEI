using AEI.Domain.Electoral;

namespace AEI.Domain.People;

/// <summary>
/// Acontecimento na história de um partido — fundação, fusão, cisão,
/// rename, dissolução (EventType). Com fonte obrigatória.
/// </summary>
public class PartyHistory
{
    public int Id { get; private set; }
    public int PartyId { get; private set; }
    public PoliticalParty? Party { get; private set; }
    public DateTime? Date { get; private set; }
    public string EventType { get; private set; } = ""; // founded|fusion|split|rename|dissolved
    public string Description { get; private set; } = "";
    public string? SourceReference { get; private set; }

    private PartyHistory() { }

    public PartyHistory(int partyId, string eventType, string description,
        DateTime? date = null, string? sourceReference = null)
    {
        PartyId = partyId;
        EventType = eventType;
        Description = description;
        Date = date;
        SourceReference = sourceReference;
    }
}
