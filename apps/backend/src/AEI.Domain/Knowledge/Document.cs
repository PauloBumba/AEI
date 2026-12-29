namespace AEI.Domain.Knowledge;

/// <summary>
/// Documento da base de conhecimento — lei, programa, discurso,
/// web-learned, qa-learned... CreatedAt alimenta a regra de freshness:
/// docs aprendidos automaticamente expiram em 90 dias.
/// </summary>
public class Document
{
    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string? DocumentType { get; private set; }
    public string? Description { get; private set; }
    public int? SourceId { get; private set; }
    public DataSource? Source { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public List<DocumentVersion> Versions { get; private set; } = [];

    private Document() { }

    public Document(string title, DateTime createdAt,
        string? documentType = null, string? description = null, int? sourceId = null)
    {
        Title = title;
        CreatedAt = createdAt;
        DocumentType = documentType;
        Description = description;
        SourceId = sourceId;
    }

    /// <summary>Re-validação: a fonte foi encontrada outra vez → renova validade.</summary>
    public void Refresh(string description, DateTime now)
    {
        Description = description;
        CreatedAt = now;
    }
}
