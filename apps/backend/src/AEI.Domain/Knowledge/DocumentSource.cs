namespace AEI.Domain.Knowledge;

/// <summary>
/// Ligação documento ↔ fonte — um documento pode vir de várias fontes,
/// uma fonte pode produzir vários documentos.
/// </summary>
public class DocumentSource
{
    public int Id { get; private set; }
    public int DocumentId { get; private set; }
    public Document? Document { get; private set; }
    public int SourceId { get; private set; }
    public DataSource? Source { get; private set; }

    private DocumentSource() { }

    public DocumentSource(int documentId, int sourceId)
    {
        DocumentId = documentId;
        SourceId = sourceId;
    }
}
