using AEI.Domain.People;

namespace AEI.Application.People.Ports;

public interface IPersonRepository
{
    Task<IReadOnlyList<Person>> SearchAsync(
        string? term = null, int take = 50,
        CancellationToken cancellationToken = default);

    /// <summary>Por id ou slug, com o agregado completo (seções,
    /// posições, mandatos, vínculos, candidaturas).</summary>
    Task<Person?> GetAsync(int? id = null, string? slug = null,
        CancellationToken cancellationToken = default);

    /// <summary>Pessoa existe? — validação de FK nos writes.</summary>
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Slug já registado? (case-insensitive)</summary>
    Task<bool> ExistsBySlugAsync(string slug, CancellationToken cancellationToken = default);

    void Add(Person person);
}

public interface IPartyHistoryRepository
{
    Task<IReadOnlyList<PartyHistory>> GetByPartyAsync(
        int partyId, CancellationToken cancellationToken = default);

    void Add(PartyHistory entry);
}

public interface ICoalitionRepository
{
    Task<IReadOnlyList<Coalition>> GetAllAsync(
        int? electionId = null, CancellationToken cancellationToken = default);

    /// <summary>Coligação por id — tracked (membros entram via Members).</summary>
    Task<Coalition?> FindByIdAsync(int id, CancellationToken cancellationToken = default);

    void Add(Coalition coalition);
}

// ── Ports de escrita dos agregados filhos (ADMIN_PANEL_SPEC /admin/pessoas) ──

public interface IMandateRepository
{
    void Add(Mandate mandate);
}

public interface IPartyMembershipRepository
{
    void Add(PartyMembership membership);
}

public interface IElectionCandidacyRepository
{
    void Add(ElectionCandidacy candidacy);
}

public interface IBiographySectionRepository
{
    void Add(BiographySection section);
}

public interface IPoliticalPositionRepository
{
    void Add(PoliticalPosition position);
}
