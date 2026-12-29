namespace AEI.Domain.Predictions;

/// <summary>
/// Estimativa de uma prediction run — SEMPRE com intervalo de incerteza;
/// nunca se apresenta como resultado oficial (DOMAIN_MODEL.md §9).
/// </summary>
public class PredictionEstimate
{
    public int Id { get; private set; }
    public int RunId { get; private set; }
    public PredictionRun? Run { get; private set; }
    public int? CandidacyId { get; private set; }
    public AEI.Domain.Electoral.Candidacy? Candidacy { get; private set; }
    public string? ProvinceCode { get; private set; }
    public decimal? PointEstimate { get; private set; }
    public decimal? LowerBound { get; private set; }
    public decimal? UpperBound { get; private set; }
    public string? UncertaintyNote { get; private set; }

    private PredictionEstimate() { }

    public PredictionEstimate(int runId, decimal? pointEstimate,
        int? candidacyId = null, string? provinceCode = null,
        decimal? lowerBound = null, decimal? upperBound = null,
        string? uncertaintyNote = null)
    {
        RunId = runId;
        PointEstimate = pointEstimate;
        CandidacyId = candidacyId;
        ProvinceCode = provinceCode;
        LowerBound = lowerBound;
        UpperBound = upperBound;
        UncertaintyNote = uncertaintyNote;
    }
}
