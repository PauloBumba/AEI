namespace AEI.Domain.Knowledge;

/// <summary>
/// Embedding semântico de um owner (document|qa|...). Vetor em JSON de
/// floats — sem pgvector; similaridade coseno em memória (escala MVP).
/// </summary>
public class TextEmbedding
{
    public int Id { get; private set; }
    public string OwnerType { get; private set; } = "";
    public int OwnerId { get; private set; }
    public string Model { get; private set; } = "";
    public string EmbeddingJson { get; private set; } = "";
    public DateTime CreatedAt { get; private set; }

    private TextEmbedding() { }

    public TextEmbedding(string ownerType, int ownerId, string model,
        string embeddingJson, DateTime createdAt)
    {
        OwnerType = ownerType;
        OwnerId = ownerId;
        Model = model;
        EmbeddingJson = embeddingJson;
        CreatedAt = createdAt;
    }
}
