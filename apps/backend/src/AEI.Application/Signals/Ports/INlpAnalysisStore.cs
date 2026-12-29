using AEI.Domain.Signals;

namespace AEI.Application.Signals.Ports;

/// <summary>
/// Persistência dos workers `aei.nlp.*` — carrega a publicação,
/// verifica análise existente (dedup) e regista ContentAnalysis
/// (append-only, model_version) + PublicationEntityLink (só com
/// método+confiança declarados).
/// </summary>
public interface INlpAnalysisStore
{
    Task<SocialPublication?> GetPublicationAsync(
        int id, CancellationToken cancellationToken = default);

    /// <summary>Já existe ContentAnalysis deste tipo para a publicação?</summary>
    Task<bool> HasAnalysisAsync(
        int publicationId, string analysisType, CancellationToken cancellationToken = default);

    /// <summary>Já existe PublicationEntityLink com esta chave?</summary>
    Task<bool> HasEntityLinkAsync(
        int publicationId, string entityType, string entityReference,
        CancellationToken cancellationToken = default);

    void AddAnalysis(ContentAnalysis analysis);

    void AddEntityLink(PublicationEntityLink link);

    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
