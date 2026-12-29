namespace AEI.Domain.Predictions;

/// <summary>
/// Sondagem pública — âncora de calibração das previsões, só com
/// metodologia documentada (DOMAIN_MODEL.md §9).
/// </summary>
public class PollingSurvey
{
    public int Id { get; private set; }
    public string Pollster { get; private set; } = "";
    public DateTime FieldworkStart { get; private set; }
    public DateTime FieldworkEnd { get; private set; }
    public int SampleSize { get; private set; }
    public string? Methodology { get; private set; }
    public string? SourceReference { get; private set; }

    public List<PollingResult> Results { get; private set; } = [];

    private PollingSurvey() { }

    public PollingSurvey(string pollster, DateTime fieldworkStart, DateTime fieldworkEnd,
        int sampleSize, string? methodology = null, string? sourceReference = null)
    {
        Pollster = pollster;
        FieldworkStart = fieldworkStart;
        FieldworkEnd = fieldworkEnd;
        SampleSize = sampleSize;
        Methodology = methodology;
        SourceReference = sourceReference;
    }
}
