namespace AEI.Domain.Knowledge;

/// <summary>
/// Versão imutável de um documento — StorageReference aponta para o
/// objeto no MinIO/URL; ContentHash deteta alterações (DOMAIN_MODEL.md §4:
/// histórico preservado, nunca UPDATE destrutivo).
/// </summary>
public class DocumentVersion
{
    public int Id { get; private set; }
    public int DocumentId { get; private set; }
    public Document? Document { get; private set; }
    public int Version { get; private set; }
    public string? StorageReference { get; private set; }
    public string? ContentHash { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private DocumentVersion() { }

    public DocumentVersion(int documentId, int version, DateTime createdAt,
        string? storageReference = null, string? contentHash = null)
    {
        DocumentId = documentId;
        Version = version;
        CreatedAt = createdAt;
        StorageReference = storageReference;
        ContentHash = contentHash;
    }
}
