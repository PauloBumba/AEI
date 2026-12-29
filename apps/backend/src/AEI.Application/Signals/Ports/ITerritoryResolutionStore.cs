using AEI.Domain.Signals;
using AEI.Domain.Territorial;

namespace AEI.Application.Signals.Ports;

/// <summary>
/// Persistência do worker `aei.territory.resolve` — carrega a
/// publicação, resolve o ProvinceGuess contra o catálogo
/// GeographicUnit e regista MentionTerritoryLink SÓ com evidência
/// (DOMAIN_MODEL.md §8/§9: nunca inferir território).
/// </summary>
public interface ITerritoryResolutionStore
{
    Task<SocialPublication?> GetPublicationAsync(
        int id, CancellationToken cancellationToken = default);

    /// <summary>Unidade provincial que corresponde ao guess (code ou nome, case-insensitive).</summary>
    Task<GeographicUnit?> FindProvinceAsync(
        string guess, CancellationToken cancellationToken = default);

    /// <summary>Já existe link para esta publicação+província? (dedup de replay)</summary>
    Task<bool> HasLinkAsync(
        int publicationId, string provinceCode, CancellationToken cancellationToken = default);

    void AddLink(MentionTerritoryLink link);

    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
