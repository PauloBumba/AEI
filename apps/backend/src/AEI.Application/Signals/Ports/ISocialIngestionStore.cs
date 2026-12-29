using AEI.Domain.Signals;

namespace AEI.Application.Signals.Ports;

/// <summary>
/// Escrita do pipeline de ingestão social — consumida pelo consumer
/// Kafka (`aei.social.raw.v1`). Não é um repositório de leitura: expõe
/// dedup por chave de negócio e persistência append-only de
/// SocialPublication. O commit fica a cargo do chamador via SaveAsync.
/// </summary>
public interface ISocialIngestionStore
{
    Task<SocialPlatform?> FindPlatformByCodeAsync(
        string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Dedup de negócio: devolve a publicação existente com o mesmo
    /// ContentHash ou a mesma (plataforma, external_content_id)?
    /// Replay do Kafka é pelo menos uma vez — esta verificação é a
    /// idempotência real. Devolve a entidade para o chamador poder
    /// re-enfileirar tarefas mesmo em replay (auto-cura).
    /// </summary>
    Task<SocialPublication?> FindPublicationAsync(
        int platformId, string externalContentId, string? contentHash,
        CancellationToken cancellationToken = default);

    void AddPublication(SocialPublication publication);

    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
