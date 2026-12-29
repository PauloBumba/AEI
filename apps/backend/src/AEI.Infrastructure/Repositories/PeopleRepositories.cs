using AEI.Application.People.Ports;
using AEI.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public class PersonRepository(DbContext dbContext) : IPersonRepository
{
    public async Task<IReadOnlyList<Person>> SearchAsync(
        string? term = null, int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Person>().AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            var pattern = $"%{term.Trim()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.FullName, pattern) ||
                (p.Slug != null && EF.Functions.ILike(p.Slug, pattern)));
        }

        return await query
            .OrderBy(p => p.FullName)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<Person?> GetAsync(int? id = null, string? slug = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Person>()
            .AsNoTracking()
            .Include(p => p.BiographySections)
            .Include(p => p.Positions)
            .Include(p => p.Mandates).ThenInclude(m => m.Election)
            .Include(p => p.Memberships).ThenInclude(m => m.Party)
            .Include(p => p.Candidacies)
                .ThenInclude(c => c.Election)
            .Include(p => p.Candidacies)
                .ThenInclude(c => c.Party)
            .Include(p => p.Candidacies)
                .ThenInclude(c => c.Coalition)
            .AsQueryable();

        if (id is not null)
            return await query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (slug is not null)
            return await query.FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);
        return null;
    }
}

public class PartyHistoryRepository(DbContext dbContext) : IPartyHistoryRepository
{
    public async Task<IReadOnlyList<PartyHistory>> GetByPartyAsync(
        int partyId, CancellationToken cancellationToken = default)
        => await dbContext.Set<PartyHistory>()
            .AsNoTracking()
            .Include(h => h.Party)
            .Where(h => h.PartyId == partyId)
            .OrderByDescending(h => h.Date)
            .ToListAsync(cancellationToken);
}

public class CoalitionRepository(DbContext dbContext) : ICoalitionRepository
{
    public async Task<IReadOnlyList<Coalition>> GetAllAsync(
        int? electionId = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Coalition>()
            .AsNoTracking()
            .Include(c => c.Election)
            .Include(c => c.Members).ThenInclude(m => m.Party)
            .AsQueryable();

        if (electionId is not null)
            query = query.Where(c => c.ElectionId == electionId);

        return await query
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }
}
