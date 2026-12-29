namespace AEI.Domain.Signals;

/// <summary>
/// Publicação coletada de uma rede social — append-only (recolha nunca
/// reescreve; deduplicação marca IsDuplicate). Métricas públicas
/// (likes/shares/views/comments) são as observadas na recolha.
///
/// Regras do DOMAIN_MODEL.md §9: menções/sentimento são sinais, não
/// intenção de voto; ProvinceGuess/TerritoryConfidence registam
/// atribuição territorial COM confiança — nunca localização do autor.
/// </summary>
public class SocialPublication
{
    public int Id { get; private set; }
    public int PlatformId { get; private set; }
    public SocialPlatform? Platform { get; private set; }
    public string ExternalContentId { get; private set; } = "";
    public string? ExternalAuthorId { get; private set; }
    public string ContentType { get; private set; } = "";   // post|video|comment|reply
    public string? TextContent { get; private set; }
    public string? Description { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public DateTime CollectedAt { get; private set; }
    public string? OriginalUrl { get; private set; }
    public long? Likes { get; private set; }
    public long? Shares { get; private set; }
    public long? Views { get; private set; }
    public long? Comments { get; private set; }
    public string? Language { get; private set; }
    public string? SourceReference { get; private set; }
    public string? RawPayloadReference { get; private set; }   // MinIO key — payload bruto quando permitido
    public string? ContentHash { get; private set; }
    public string? ProvinceGuess { get; private set; }
    public double? TerritoryConfidence { get; private set; }
    public bool IsDuplicate { get; private set; }

    public List<PublicationEntityLink> EntityLinks { get; private set; } = [];
    public List<ContentAnalysis> Analyses { get; private set; } = [];

    private SocialPublication() { }

    public SocialPublication(int platformId, string externalContentId, string contentType,
        DateTime collectedAt, string? textContent = null, string? description = null,
        DateTime? publishedAt = null, string? externalAuthorId = null,
        string? originalUrl = null, long? likes = null, long? shares = null,
        long? views = null, long? comments = null, string? language = null,
        string? sourceReference = null, string? rawPayloadReference = null,
        string? contentHash = null, string? provinceGuess = null,
        double? territoryConfidence = null, bool isDuplicate = false)
    {
        PlatformId = platformId;
        ExternalContentId = externalContentId;
        ContentType = contentType;
        CollectedAt = collectedAt;
        TextContent = textContent;
        Description = description;
        PublishedAt = publishedAt;
        ExternalAuthorId = externalAuthorId;
        OriginalUrl = originalUrl;
        Likes = likes;
        Shares = shares;
        Views = views;
        Comments = comments;
        Language = language;
        SourceReference = sourceReference;
        RawPayloadReference = rawPayloadReference;
        ContentHash = contentHash;
        ProvinceGuess = provinceGuess;
        TerritoryConfidence = territoryConfidence;
        IsDuplicate = isDuplicate;
    }
}
