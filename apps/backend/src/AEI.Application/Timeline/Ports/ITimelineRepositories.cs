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
}

public interface IPoliticalEventRepository
{
    Task<IReadOnlyList<PoliticalEvent>> GetEventsAsync(
        string? entityType = null, string? entityReference = null,
        string? territoryCode = null, int take = 50,
        CancellationToken cancellationToken = default);
}

public interface IPublicStatementRepository
{
    Task<IReadOnlyList<PublicStatement>> GetStatementsAsync(
        int? personId = null, int take = 50,
        CancellationToken cancellationToken = default);
}

public interface IProposalRepository
{
    Task<IReadOnlyList<Proposal>> GetProposalsAsync(
        int? electionId = null, int? partyId = null, int take = 50,
        CancellationToken cancellationToken = default);
}
