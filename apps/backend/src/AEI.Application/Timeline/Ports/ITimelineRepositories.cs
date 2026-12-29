using AEI.Domain.Timeline;

namespace AEI.Application.Timeline.Ports;

public interface IElectionCalendarRepository
{
    Task<IReadOnlyList<ElectionCycle>> GetCyclesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ElectionRound>> GetRoundsAsync(
        int? electionId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ElectionTimelineEntry>> GetTimelineEntriesAsync(
        int? electionId = null, int take = 100,
        CancellationToken cancellationToken = default);

    void Add(ElectionCycle cycle);
    void Add(ElectionRound round);
    void Add(ElectionTimelineEntry entry);
}

public interface IPoliticalEventRepository
{
    Task<IReadOnlyList<PoliticalEvent>> GetEventsAsync(
        string? entityType = null, string? entityReference = null,
        string? territoryCode = null, int take = 50,
        CancellationToken cancellationToken = default);

    void Add(PoliticalEvent politicalEvent);
}

public interface IPublicStatementRepository
{
    Task<IReadOnlyList<PublicStatement>> GetStatementsAsync(
        int? personId = null, int take = 50,
        CancellationToken cancellationToken = default);

    void Add(PublicStatement statement);
}

public interface IProposalRepository
{
    Task<IReadOnlyList<Proposal>> GetProposalsAsync(
        int? electionId = null, int? partyId = null, int take = 50,
        CancellationToken cancellationToken = default);

    void Add(Proposal proposal);
}
