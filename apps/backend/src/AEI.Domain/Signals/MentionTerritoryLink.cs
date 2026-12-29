namespace AEI.Domain.Signals;

/// <summary>
/// Localização territorial de uma menção — SÓ com evidência
/// (DOMAIN_MODEL.md §9). ProvinceCode null = localização
/// desconhecida; nunca inferir a partir da plataforma.
/// </summary>
public class MentionTerritoryLink
{
    public int Id { get; private set; }
    public int? PublicationId { get; private set; }
    public SocialPublication? Publication { get; private set; }
    public string? EntityType { get; private set; }
    public string? EntityReference { get; private set; }
    public string? ProvinceCode { get; private set; }
    public double? Confidence { get; private set; }
    public string? Evidence { get; private set; }

    private MentionTerritoryLink() { }

    public MentionTerritoryLink(string? provinceCode, string? evidence = null,
        int? publicationId = null, string? entityType = null,
        string? entityReference = null, double? confidence = null)
    {
        PublicationId = publicationId;
        EntityType = entityType;
        EntityReference = entityReference;
        ProvinceCode = provinceCode;
        Confidence = confidence;
        Evidence = evidence;
    }
}
