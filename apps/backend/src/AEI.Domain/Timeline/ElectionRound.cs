using AEI.Domain.Electoral;

namespace AEI.Domain.Timeline;

/// <summary>
/// Ronda de uma eleição — 1ª volta, 2ª volta, fase (DOMAIN_MODEL.md §3).
/// </summary>
public class ElectionRound
{
    public int Id { get; private set; }
    public int ElectionId { get; private set; }
    public Election? Election { get; private set; }
    public int Number { get; private set; }
    public DateTime? Date { get; private set; }
    public string? SourceReference { get; private set; }

    private ElectionRound() { }

    public ElectionRound(int electionId, int number,
        DateTime? date = null, string? sourceReference = null)
    {
        ElectionId = electionId;
        Number = number;
        Date = date;
        SourceReference = sourceReference;
    }
}
