using AEI.Domain.Electoral;

namespace AEI.Domain.Timeline;

/// <summary>
/// Marco oficial datado de uma eleição — convocação, propaganda,
/// apuramento... (DOMAIN_MODEL.md §3). Com fonte.
/// </summary>
public class ElectionTimelineEntry
{
    public int Id { get; private set; }
    public int ElectionId { get; private set; }
    public Election? Election { get; private set; }
    public DateTime Date { get; private set; }
    public string Title { get; private set; } = "";
    public string? Description { get; private set; }
    public string? SourceReference { get; private set; }

    private ElectionTimelineEntry() { }

    public ElectionTimelineEntry(int electionId, DateTime date, string title,
        string? description = null, string? sourceReference = null)
    {
        ElectionId = electionId;
        Date = date;
        Title = title;
        Description = description;
        SourceReference = sourceReference;
    }
}
