namespace AEI.Domain.Predictions;

/// <summary>Resultado de uma sondagem para uma candidatura (percentagem + margem de erro).</summary>
public class PollingResult
{
    public int Id { get; private set; }
    public int SurveyId { get; private set; }
    public PollingSurvey? Survey { get; private set; }
    public int? CandidacyId { get; private set; }
    public AEI.Domain.Electoral.Candidacy? Candidacy { get; private set; }
    public decimal Percentage { get; private set; }
    public decimal? MarginOfError { get; private set; }

    private PollingResult() { }

    public PollingResult(int surveyId, decimal percentage, int? candidacyId = null,
        decimal? marginOfError = null)
    {
        SurveyId = surveyId;
        Percentage = percentage;
        CandidacyId = candidacyId;
        MarginOfError = marginOfError;
    }
}
