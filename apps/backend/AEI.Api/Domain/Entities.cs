namespace AEI.Api.Domain;

// ===== Dados eleitorais =====
public class Province
{
    public int Id { get; set; }
    public string Code { get; set; } = "";      // BGO, CNO, ...
    public string Name { get; set; } = "";
    public string? Capital { get; set; }
}

public class Election
{
    public int Id { get; set; }
    public int Year { get; set; }
    public string Type { get; set; } = "";      // presidencial|legislativas|provinciais|autárquicas
    public DateTime? FirstRoundDate { get; set; }
    public DateTime? SecondRoundDate { get; set; }
    public string? OfficialSource { get; set; }
}

public class Party
{
    public int Id { get; set; }
    public string Acronym { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTime? FoundedAt { get; set; }
}

public class Coalition
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public Election? Election { get; set; }
    public int? ElectionId { get; set; }
}

public class Candidate
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? BallotName { get; set; }
    public Party? Party { get; set; }
    public int? PartyId { get; set; }
    public Coalition? Coalition { get; set; }
    public int? CoalitionId { get; set; }
    public Election? Election { get; set; }
    public int? ElectionId { get; set; }
}

public class OfficialResult
{
    public int Id { get; set; }
    public Election Election { get; set; } = null!;
    public int ElectionId { get; set; }
    public Province? Province { get; set; }
    public int? ProvinceId { get; set; }
    public Candidate? Candidate { get; set; }
    public int? CandidateId { get; set; }
    public int? Round { get; set; }
    public long? Votes { get; set; }
    public decimal? Percentage { get; set; }
    public string? SourceReference { get; set; }
    public DateTime? PublishedAt { get; set; }
}

// ===== Redes sociais =====
public class SocialPlatform
{
    public int Id { get; set; }
    public string Code { get; set; } = "";      // facebook|tiktok|youtube|x|...
    public string Name { get; set; } = "";
    public string? ApiStatus { get; set; }       // available|requires_credentials|restricted
}

public class MonitorTarget
{
    public int Id { get; set; }
    public SocialPlatform Platform { get; set; } = null!;
    public int PlatformId { get; set; }
    public string Kind { get; set; } = "";       // page|channel|profile|term|keyword|event|theme
    public string Reference { get; set; } = "";
    public string? DisplayName { get; set; }
    public Candidate? Candidate { get; set; }
    public int? CandidateId { get; set; }
    public Party? Party { get; set; }
    public int? PartyId { get; set; }
    public bool Active { get; set; } = true;
}

public class SocialPublication
{
    public int Id { get; set; }
    public SocialPlatform Platform { get; set; } = null!;
    public int PlatformId { get; set; }
    public string ExternalContentId { get; set; } = "";
    public string? ExternalAuthorId { get; set; }
    public string ContentType { get; set; } = "";   // post|video|comment|reply
    public string? TextContent { get; set; }
    public string? Description { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CollectedAt { get; set; } = DateTime.UtcNow;
    public string? OriginalUrl { get; set; }
    public long? Likes { get; set; }
    public long? Shares { get; set; }
    public long? Views { get; set; }
    public long? Comments { get; set; }
    public string? Language { get; set; }
    public string? SourceReference { get; set; }
    public string? RawPayloadReference { get; set; }   // MinIO key — payload bruto quando permitido
    public string? ContentHash { get; set; }
    public string? ProvinceGuess { get; set; }         // atribuição territorial COM nível de confiança (ver ContentAnalysis)
    public double? TerritoryConfidence { get; set; }
    public bool IsDuplicate { get; set; }
}

public class PublicationEntityLink
{
    public int Id { get; set; }
    public SocialPublication Publication { get; set; } = null!;
    public int PublicationId { get; set; }
    public string EntityType { get; set; } = "";   // candidate|party|coalition|person|topic
    public string EntityReference { get; set; } = "";
    public double? Confidence { get; set; }
    public string? Method { get; set; }            // llm|regex|manual
}

public class ContentAnalysis
{
    public int Id { get; set; }
    public SocialPublication Publication { get; set; } = null!;
    public int PublicationId { get; set; }
    public string AnalysisType { get; set; } = "";  // sentiment|entities|topics|territory|event
    public string? ResultJson { get; set; }
    public double? Confidence { get; set; }
    public string? ModelVersion { get; set; }
    public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;
}

public class AttentionMetric
{
    public int Id { get; set; }
    public string Scope { get; set; } = "";         // national|province|entity
    public string? ProvinceCode { get; set; }
    public string? EntityType { get; set; }
    public string? EntityReference { get; set; }
    public DateTime WindowStart { get; set; }
    public DateTime WindowEnd { get; set; }
    public long PublicationsCount { get; set; }
    public long TotalEngagement { get; set; }
    public double? SentimentScore { get; set; }      // -1..1 — NÃO é intenção de voto
}

// ===== Previsões =====
public class PredictionModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Version { get; set; } = "";
    public string Methodology { get; set; } = "";
    public bool IsActive { get; set; }
}

public class PredictionRun
{
    public int Id { get; set; }
    public PredictionModel Model { get; set; } = null!;
    public int ModelId { get; set; }
    public Election? Election { get; set; }
    public int? ElectionId { get; set; }
    public DateTime RunAt { get; set; } = DateTime.UtcNow;
    public string? InputSnapshot { get; set; }
}

public class PredictionEstimate
{
    public int Id { get; set; }
    public PredictionRun Run { get; set; } = null!;
    public int RunId { get; set; }
    public Candidate? Candidate { get; set; }
    public int? CandidateId { get; set; }
    public string? ProvinceCode { get; set; }
    public decimal? PointEstimate { get; set; }     // probabilidade/estimativa central
    public decimal? LowerBound { get; set; }
    public decimal? UpperBound { get; set; }
    public string? UncertaintyNote { get; set; }
}

public class PredictionScenario
{
    public int Id { get; set; }
    public PredictionRun Run { get; set; } = null!;
    public int RunId { get; set; }
    public string Name { get; set; } = "";
    public string? Assumptions { get; set; }
    public decimal? Probability { get; set; }
}

public class BacktestResult
{
    public int Id { get; set; }
    public PredictionModel Model { get; set; } = null!;
    public int ModelId { get; set; }
    public Election? Election { get; set; }
    public int? ElectionId { get; set; }
    public string Metric { get; set; } = "";        // mae|rmse|accuracy|...
    public double? Value { get; set; }
    public string? Details { get; set; }
}

public class PollingSurvey
{
    public int Id { get; set; }
    public string Pollster { get; set; } = "";
    public DateTime FieldworkStart { get; set; }
    public DateTime FieldworkEnd { get; set; }
    public int SampleSize { get; set; }
    public string? Methodology { get; set; }
    public string? SourceReference { get; set; }
}

public class CollectionRun
{
    public int Id { get; set; }
    public SocialPlatform Platform { get; set; } = null!;
    public int PlatformId { get; set; }
    public string CollectorName { get; set; } = "";
    public MonitorTarget? Target { get; set; }
    public int? TargetId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAt { get; set; }
    public string Status { get; set; } = "running";  // running|ok|failed|requires_credentials
    public int ItemsCollected { get; set; }
    public int ItemsRejected { get; set; }
    public string? Error { get; set; }
    public string? CorrelationId { get; set; }
}
