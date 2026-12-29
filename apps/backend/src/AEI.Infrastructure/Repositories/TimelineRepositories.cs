using AEI.Application.Timeline.Ports;
using AEI.Domain.Timeline;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public class ElectionCalendarRepository(DbContext dbContext) : IElectionCalendarRepository
{
    public async Task<IReadOnlyList<ElectionCycle>> GetCyclesAsync(CancellationToken cancellationToken = default)
        => await dbContext.Set<ElectionCycle>().AsNoTracking()
            .OrderBy(c => c.StartYear).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ElectionRound>> GetRoundsAsync(
        int? electionId = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<ElectionRound>()
            .AsNoTracking().Include(r => r.Election).AsQueryable();
        if (electionId is not null)
            query = query.Where(r => r.ElectionId == electionId);
        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ElectionTimelineEntry>> GetTimelineEntriesAsync(
        int? electionId = null, int take = 100,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<ElectionTimelineEntry>()
            .AsNoTracking().Include(e => e.Election).AsQueryable();
        if (electionId is not null)
            query = query.Where(e => e.ElectionId == electionId);
        return await query
            .OrderByDescending(e => e.Date)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(ElectionCycle cycle) => dbContext.Set<ElectionCycle>().Add(cycle);
    public void Add(ElectionRound round) => dbContext.Set<ElectionRound>().Add(round);
    public void Add(ElectionTimelineEntry entry) => dbContext.Set<ElectionTimelineEntry>().Add(entry);
}

public class PoliticalEventRepository(DbContext dbContext) : IPoliticalEventRepository
{
    public async Task<IReadOnlyList<PoliticalEvent>> GetEventsAsync(
        string? entityType = null, string? entityReference = null,
        string? territoryCode = null, int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<PoliticalEvent>()
            .AsNoTracking()
            .Include(e => e.EntityLinks)
            .AsQueryable();

        if (entityType is not null)
            query = query.Where(e => e.EntityLinks.Any(
                l => l.EntityType == entityType));
        if (entityReference is not null)
            query = query.Where(e => e.EntityLinks.Any(
                l => l.EntityReference == entityReference));
        if (territoryCode is not null)
            query = query.Where(e => e.TerritoryCode == territoryCode);

        return await query
            .OrderByDescending(e => e.Date)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(PoliticalEvent politicalEvent)
        => dbContext.Set<PoliticalEvent>().Add(politicalEvent);
}

public class PublicStatementRepository(DbContext dbContext) : IPublicStatementRepository
{
    public async Task<IReadOnlyList<PublicStatement>> GetStatementsAsync(
        int? personId = null, int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<PublicStatement>()
            .AsNoTracking()
            .Include(s => s.Person)
            .Include(s => s.Candidate)
            .Include(s => s.Source)
            .AsQueryable();

        if (personId is not null)
            query = query.Where(s => s.PersonId == personId);

        return await query
            .OrderByDescending(s => s.Date)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(PublicStatement statement)
        => dbContext.Set<PublicStatement>().Add(statement);
}

public class ProposalRepository(DbContext dbContext) : IProposalRepository
{
    public async Task<IReadOnlyList<Proposal>> GetProposalsAsync(
        int? electionId = null, int? partyId = null, int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Proposal>()
            .AsNoTracking()
            .Include(p => p.Election)
            .Include(p => p.Party)
            .Include(p => p.Candidate)
            .Include(p => p.Claims).ThenInclude(c => c.SourceClaim).ThenInclude(sc => sc!.Source)
            .AsQueryable();

        if (electionId is not null)
            query = query.Where(p => p.ElectionId == electionId);
        if (partyId is not null)
            query = query.Where(p => p.PartyId == partyId);

        return await query
            .OrderBy(p => p.Title)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(Proposal proposal)
        => dbContext.Set<Proposal>().Add(proposal);
}
