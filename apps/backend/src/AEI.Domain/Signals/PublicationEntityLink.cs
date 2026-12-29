namespace AEI.Domain.Signals;

/// <summary>
/// Ligação publicação ↔ entidade (person/party/topic) — classificação IA
/// ou manual, com método e confiança declarados.
/// </summary>
public class PublicationEntityLink
{
    public int Id { get; private set; }
    public int PublicationId { get; private set; }
    public SocialPublication? Publication { get; private set; }
    public string EntityType { get; private set; } = "";   // candidate|party|coalition|person|topic
    public string EntityReference { get; private set; } = "";
    public double? Confidence { get; private set; }
    public string? Method { get; private set; }            // llm|regex|manual

    private PublicationEntityLink() { }

    public PublicationEntityLink(int publicationId, string entityType, string entityReference,
        double? confidence = null, string? method = null)
    {
        PublicationId = publicationId;
        EntityType = entityType;
        EntityReference = entityReference;
        Confidence = confidence;
        Method = method;
    }
}
