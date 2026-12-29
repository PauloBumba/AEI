namespace AEI.Domain.Signals;

/// <summary>
/// Análise de conteúdo de uma publicação — append-only com
/// model_version (reprocessamento cria nova linha, nunca UPDATE).
/// AnalysisType: sentiment|entities|topics|territory|event.
/// </summary>
public class ContentAnalysis
{
    public int Id { get; private set; }
    public int PublicationId { get; private set; }
    public SocialPublication? Publication { get; private set; }
    public string AnalysisType { get; private set; } = "";
    public string? ResultJson { get; private set; }
    public double? Confidence { get; private set; }
    public string? ModelVersion { get; private set; }
    public DateTime AnalyzedAt { get; private set; }

    private ContentAnalysis() { }

    public ContentAnalysis(int publicationId, string analysisType, DateTime analyzedAt,
        string? resultJson = null, double? confidence = null, string? modelVersion = null)
    {
        PublicationId = publicationId;
        AnalysisType = analysisType;
        AnalyzedAt = analyzedAt;
        ResultJson = resultJson;
        Confidence = confidence;
        ModelVersion = modelVersion;
    }
}
