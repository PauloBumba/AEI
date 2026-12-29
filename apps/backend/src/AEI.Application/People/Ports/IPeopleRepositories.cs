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
}

public interface IPartyHistoryRepository
{
    Task<IReadOnlyList<PartyHistory>> GetByPartyAsync(
        int partyId, CancellationToken cancellationToken = default);
}

public interface ICoalitionRepository
{
    Task<IReadOnlyList<Coalition>> GetAllAsync(
        int? electionId = null, CancellationToken cancellationToken = default);
}
