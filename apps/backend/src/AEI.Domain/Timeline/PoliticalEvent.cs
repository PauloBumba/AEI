namespace AEI.Domain.Timeline;

/// <summary>
/// Acontecimento político datado — com fonte (DOMAIN_MODEL.md §4).
/// Envolve pessoas/partidos/eleições via EventEntityLink.
/// </summary>
public class PoliticalEvent
{
    public int Id { get; private set; }
    public DateTime Date { get; private set; }
    public string Title { get; private set; } = "";
    public string? Description { get; private set; }
    public string? TerritoryCode { get; private set; }
    public string? SourceReference { get; private set; }
    public List<EventEntityLink> EntityLinks { get; private set; } = [];

    private PoliticalEvent() { }

    public PoliticalEvent(DateTime date, string title,
        string? description = null, string? territoryCode = null,
        string? sourceReference = null)
    {
        Date = date;
        Title = title;
        Description = description;
        TerritoryCode = territoryCode;
        SourceReference = sourceReference;
    }
}
