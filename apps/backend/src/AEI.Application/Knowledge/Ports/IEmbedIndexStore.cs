using AEI.Domain.Knowledge;

namespace AEI.Application.Knowledge.Ports;

/// <summary>
/// Persistência do worker `aei.embed.index` — resolve o texto do
/// owner (document|publication), verifica embedding existente (dedup)
/// e regista TextEmbedding (vetor JSON + modelo — proveniência).
/// </summary>
public interface IEmbedIndexStore
{
    /// <summary>Texto a indexar do owner; null se o owner não existe.</summary>
    Task<string?> LoadOwnerTextAsync(
        string ownerType, int ownerId, CancellationToken cancellationToken = default);

    /// <summary>Já existe TextEmbedding para este owner?</summary>
    Task<bool> HasEmbeddingAsync(
        string ownerType, int ownerId, CancellationToken cancellationToken = default);

    void AddEmbedding(TextEmbedding embedding);

    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
