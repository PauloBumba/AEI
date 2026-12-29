using AEI.Domain.Electoral;

namespace AEI.Application.Electoral.Ports;

public interface IProvinceRepository
{
    Task<IReadOnlyList<Province>> GetAllAsync(CancellationToken cancellationToken = default);
}

public interface IElectionRepository
{
    Task<IReadOnlyList<Election>> GetAllAsync(CancellationToken cancellationToken = default);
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
