namespace AEI.Domain.Signals;

/// <summary>
/// Agregado de atenção — menções/engagement/sentimento por
/// entidade×território×período×plataforma. Scope: national|province|entity.
/// SentimentScore (-1..1) é sinal de tom, NÃO intenção de voto.
/// </summary>
public class AttentionMetric
{
    public int Id { get; private set; }
    public string Scope { get; private set; } = "";
    public string? ProvinceCode { get; private set; }
    public string? EntityType { get; private set; }
    public string? EntityReference { get; private set; }
    public DateTime WindowStart { get; private set; }
    public DateTime WindowEnd { get; private set; }
    public long PublicationsCount { get; private set; }
    public long TotalEngagement { get; private set; }
    public double? SentimentScore { get; private set; }

    private AttentionMetric() { }

    public AttentionMetric(string scope, DateTime windowStart, DateTime windowEnd,
        long publicationsCount, long totalEngagement,
        string? provinceCode = null, string? entityType = null,
        string? entityReference = null, double? sentimentScore = null)
    {
        Scope = scope;
        WindowStart = windowStart;
        WindowEnd = windowEnd;
        PublicationsCount = publicationsCount;
        TotalEngagement = totalEngagement;
        ProvinceCode = provinceCode;
        EntityType = entityType;
        EntityReference = entityReference;
        SentimentScore = sentimentScore;
    }
}
