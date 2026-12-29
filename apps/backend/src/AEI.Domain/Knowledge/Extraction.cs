namespace AEI.Domain.Knowledge;

/// <summary>
/// Resultado de extração sobre uma versão de documento — texto, entidades,
/// tabelas... ResultJson guarda o payload cru da extração; ModelVersion
/// regista qual modelo a produziu (reprodutibilidade).
/// </summary>
public class Extraction
{
    public int Id { get; private set; }
    public int DocumentVersionId { get; private set; }
    public DocumentVersion? Version { get; private set; }
    public string ExtractionType { get; private set; } = "";
    public string? ResultJson { get; private set; }
    public string? ModelVersion { get; private set; }
    public DateTime ExtractedAt { get; private set; }

    private Extraction() { }

    public Extraction(int documentVersionId, string extractionType,
        DateTime extractedAt, string? resultJson = null, string? modelVersion = null)
    {
        DocumentVersionId = documentVersionId;
        ExtractionType = extractionType;
        ResultJson = resultJson;
        ModelVersion = modelVersion;
        ExtractedAt = extractedAt;
    }
}
