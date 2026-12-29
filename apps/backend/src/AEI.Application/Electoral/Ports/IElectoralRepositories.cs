using AEI.Domain.Electoral;

namespace AEI.Application.Electoral.Ports;

public interface IProvinceRepository
{
    Task<IReadOnlyList<Province>> GetAllAsync(CancellationToken cancellationToken = default);
}

public interface IElectionRepository
{
    Task<IReadOnlyList<Election>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Eleição existe? — validação de FK nos writes de People/Timeline.</summary>
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>Partidos — referência para vínculos e validação de FK.</summary>
public interface IPartyRepository
{
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>Candidaturas de boletim (tabela Candidates) — referência para propostas/declarações.</summary>
public interface ICandidacyRepository
{
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
}

public interface IElectoralResultRepository
{
    Task<IReadOnlyList<ElectoralResult>> GetResultsAsync(
        int? electionId = null,
        int? provinceId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Versões "correntes" de uma eleição — a linha mais recente por
    /// (ProvinceId, CandidacyId, Round, VoteCategory) que ainda não foi
    /// substituída. Base do supersedes na ingestão versionada.
    /// </summary>
    Task<IReadOnlyList<ElectoralResult>> GetCurrentResultsAsync(
        int electionId, CancellationToken cancellationToken = default);

    void Add(ElectoralResult result);
}
