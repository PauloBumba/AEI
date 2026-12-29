using System.Text.Json.Serialization;

namespace AEI.Application.Signals.Contracts;

/// <summary>
/// Envelope de evento do pipeline de ingestão — emitido pelos coletores
/// Python (apps/ai/aei_collectors/kafka_events.py) no tópico
/// `aei.social.raw.v1`. Contrato versionado (`EventVersion` semver):
/// consumers ignoram versões desconhecidas (EVENT_DRIVEN_ARCHITECTURE §4).
/// Chaves em PascalCase como o produtor emite.
/// </summary>
public sealed record SocialContentCollectedEnvelope
{
    [JsonPropertyName("EventId")] public string? EventId { get; init; }
    [JsonPropertyName("EventType")] public string? EventType { get; init; }
    [JsonPropertyName("EventVersion")] public string? EventVersion { get; init; }
    [JsonPropertyName("OccurredAt")] public DateTime OccurredAt { get; init; }
    [JsonPropertyName("CorrelationId")] public string? CorrelationId { get; init; }
    [JsonPropertyName("CausationId")] public string? CausationId { get; init; }
    [JsonPropertyName("SourceId")] public string? SourceId { get; init; }
    [JsonPropertyName("Payload")] public SocialContentPayload? Payload { get; init; }
    [JsonPropertyName("ModelVersion")] public string? ModelVersion { get; init; }
}

/// <summary>
/// Payload = SocialContent normalizado do coletor (models.py) — chaves
/// snake_case exatamente como o pydantic `model_dump(mode="json")` emite.
/// </summary>
public sealed record SocialContentPayload
{
    [JsonPropertyName("platform")] public string? Platform { get; init; }
    [JsonPropertyName("external_content_id")] public string? ExternalContentId { get; init; }
    [JsonPropertyName("external_author_id")] public string? ExternalAuthorId { get; init; }
    [JsonPropertyName("content_type")] public string? ContentType { get; init; }
    [JsonPropertyName("text_content")] public string? TextContent { get; init; }
    [JsonPropertyName("description")] public string? Description { get; init; }
    [JsonPropertyName("published_at")] public DateTime? PublishedAt { get; init; }
    [JsonPropertyName("collected_at")] public DateTime? CollectedAt { get; init; }
    [JsonPropertyName("original_url")] public string? OriginalUrl { get; init; }
    [JsonPropertyName("engagement")] public EngagementPayload? Engagement { get; init; }
    [JsonPropertyName("language")] public string? Language { get; init; }
    [JsonPropertyName("source_reference")] public string? SourceReference { get; init; }
    [JsonPropertyName("raw_payload_reference")] public string? RawPayloadReference { get; init; }
    [JsonPropertyName("content_hash")] public string? ContentHash { get; init; }
}

public sealed record EngagementPayload
{
    [JsonPropertyName("likes")] public long? Likes { get; init; }
    [JsonPropertyName("shares")] public long? Shares { get; init; }
    [JsonPropertyName("comments")] public long? Comments { get; init; }
    [JsonPropertyName("views")] public long? Views { get; init; }
    [JsonPropertyName("replies")] public long? Replies { get; init; }
}
