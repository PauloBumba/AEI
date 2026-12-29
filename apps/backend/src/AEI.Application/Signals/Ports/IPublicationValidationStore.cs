using AEI.Domain.Knowledge;
using AEI.Domain.Signals;

namespace AEI.Application.Signals.Ports;

/// <summary>
/// Persistência do worker `aei.ingest.validate` — carrega a publicação,
/// verifica se já foi validada e regista o ValidationRecord
/// (entityType="publication") na fila editorial.
/// </summary>
public interface IPublicationValidationStore
{
    Task<SocialPublication?> GetPublicationAsync(
        int id, CancellationToken cancellationToken = default);

    /// <summary>Já existe ValidationRecord para esta publicação?</summary>
    Task<bool> HasValidationAsync(
        int publicationId, CancellationToken cancellationToken = default);

    void AddValidation(ValidationRecord record);

    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
