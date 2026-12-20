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

// ===== Pessoas e mandatos =====
public class Person
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Slug { get; set; }
    public DateTime? BirthDate { get; set; }
    public string? Biography { get; set; }
}

public class BiographySection
{
    public int Id { get; set; }
    public Person Person { get; set; } = null!;
    public int PersonId { get; set; }
    public string Section { get; set; } = "";       // formação|carreira|obras|...
    public string Content { get; set; } = "";
    public string? SourceReference { get; set; }
}

public class PartyMembership
{
    public int Id { get; set; }
    public Person Person { get; set; } = null!;
    public int PersonId { get; set; }
    public Party Party { get; set; } = null!;
    public int PartyId { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public string? Role { get; set; }
}

public class Mandate
{
    public int Id { get; set; }
    public Person Person { get; set; } = null!;
    public int PersonId { get; set; }
    public string Office { get; set; } = "";        // presidente|deputado|governador|...
    public string? TerritoryCode { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public Election? Election { get; set; }
    public int? ElectionId { get; set; }
}

// ===== Ciclo eleitoral =====
public class ElectionTimelineEntry
{
    public int Id { get; set; }
    public Election Election { get; set; } = null!;
    public int ElectionId { get; set; }
    public DateTime Date { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? SourceReference { get; set; }
}

public class Proposal
{
    public int Id { get; set; }
    public Candidate? Candidate { get; set; }
    public int? CandidateId { get; set; }
    public Party? Party { get; set; }
    public int? PartyId { get; set; }
    public Election? Election { get; set; }
    public int? ElectionId { get; set; }
    public string Title { get; set; } = "";
    public string? Content { get; set; }
    public string? SourceReference { get; set; }
}

// ===== Fontes e proveniência =====
public class DataSource
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "";          // official|news|social|document|survey
    public string? Url { get; set; }
    public string? ReliabilityNote { get; set; }
    public bool Active { get; set; } = true;
}

public class SourceClaim
{
    public int Id { get; set; }
    public DataSource Source { get; set; } = null!;
    public int SourceId { get; set; }
    public string Claim { get; set; } = "";
    public string? EntityType { get; set; }
    public string? EntityReference { get; set; }
    public string? TerritoryCode { get; set; }
    public string VerificationStatus { get; set; } = "unverified"; // unverified|verified|disputed|rejected
    public string? SourceReference { get; set; }
    public DateTime CollectedAt { get; set; } = DateTime.UtcNow;
}

public class Document
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? DocumentType { get; set; }        // lei|programa|discursos|resultado|...
    public string? Description { get; set; }
    public DataSource? Source { get; set; }
    public int? SourceId { get; set; }
}

public class DocumentVersion
{
    public int Id { get; set; }
    public Document Document { get; set; } = null!;
    public int DocumentId { get; set; }
    public int Version { get; set; }
    public string? StorageReference { get; set; }   // MinIO key / URL
    public string? ContentHash { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Extraction
{
    public int Id { get; set; }
    public DocumentVersion Version { get; set; } = null!;
    public int DocumentVersionId { get; set; }
    public string ExtractionType { get; set; } = ""; // text|entities|tables|...
    public string? ResultJson { get; set; }
    public string? ModelVersion { get; set; }
    public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;
}

public class ValidationRecord
{
    public int Id { get; set; }
    public string EntityType { get; set; } = "";     // claim|extraction|publication|result
    public int EntityId { get; set; }
    public string Status { get; set; } = "pending";  // pending|approved|rejected|needs_review
    public string? Reviewer { get; set; }
    public string? Notes { get; set; }
    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;
}

// ===== Geografia =====
public class GeographicUnit
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Level { get; set; } = "";          // province|municipality|commune|locality
    public GeographicUnit? Parent { get; set; }
    public int? ParentId { get; set; }
}

public class TerritoryVersion
{
    public int Id { get; set; }
    public GeographicUnit Unit { get; set; } = null!;
    public int UnitId { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public string? GeometryReference { get; set; }   // PostGIS geography — NTS pendente
    public string? SourceReference { get; set; }
}

public class TerritorialMapping
{
    public int Id { get; set; }
    public string FromCode { get; set; } = "";
    public string ToCode { get; set; } = "";
    public string MappingType { get; set; } = "";    // admin_change|merge|split|rename
    public DateTime EffectiveFrom { get; set; }
    public string? SourceReference { get; set; }
}

// ===== Investigação (Research Desk) =====
public class ResearchSession
{
    public int Id { get; set; }
    public string? AnonymousId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
}

public class ResearchQuery
{
    public int Id { get; set; }
    public ResearchSession Session { get; set; } = null!;
    public int SessionId { get; set; }
    public string Question { get; set; } = "";
    public DateTime AskedAt { get; set; } = DateTime.UtcNow;
}

public class ResearchAnswer
{
    public int Id { get; set; }
    public ResearchQuery Query { get; set; } = null!;
    public int QueryId { get; set; }
    public string Answer { get; set; } = "";
    public string? ModelVersion { get; set; }
    public DateTime AnsweredAt { get; set; } = DateTime.UtcNow;
}

public class ResearchCitation
{
    public int Id { get; set; }
    public ResearchAnswer Answer { get; set; } = null!;
    public int AnswerId { get; set; }
    public string TargetType { get; set; } = "";     // result|document|claim|publication|metric
    public int TargetId { get; set; }
    public string? Snippet { get; set; }
}

// ===== Governança =====
public class AdminUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "viewer";      // viewer|editor|admin|operator
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public int Id { get; set; }
    public string Actor { get; set; } = "";           // user|system|collector
    public string Action { get; set; } = "";          // create|update|delete|publish|import
    public string EntityType { get; set; } = "";
    public int? EntityId { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

// ===== Mensageria (outbox/inbox — Entrega 1+) =====
public class OutboxMessage
{
    public int Id { get; set; }
    public string Topic { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAt { get; set; }
}

public class InboxMessage
{
    public int Id { get; set; }
    public string MessageId { get; set; } = "";
    public string Consumer { get; set; } = "";
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public string? ProcessingStatus { get; set; }
}
