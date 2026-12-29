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

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => dbContext.Set<Person>().AnyAsync(p => p.Id == id, cancellationToken);

    public Task<bool> ExistsBySlugAsync(string slug, CancellationToken cancellationToken = default)
        => dbContext.Set<Person>().AnyAsync(
            p => p.Slug != null && p.Slug.ToLower() == slug.ToLower(), cancellationToken);

    public void Add(Person person)
        => dbContext.Set<Person>().Add(person);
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

    public void Add(PartyHistory entry)
        => dbContext.Set<PartyHistory>().Add(entry);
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

    public Task<Coalition?> FindByIdAsync(int id, CancellationToken cancellationToken = default)
        => dbContext.Set<Coalition>()
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public void Add(Coalition coalition)
        => dbContext.Set<Coalition>().Add(coalition);
}

// ── Repositórios de escrita dos agregados filhos ──

public class MandateRepository(DbContext dbContext) : IMandateRepository
{
    public void Add(Mandate mandate) => dbContext.Set<Mandate>().Add(mandate);
}

public class PartyMembershipRepository(DbContext dbContext) : IPartyMembershipRepository
{
    public void Add(PartyMembership membership) => dbContext.Set<PartyMembership>().Add(membership);
}

public class ElectionCandidacyRepository(DbContext dbContext) : IElectionCandidacyRepository
{
    public void Add(ElectionCandidacy candidacy) => dbContext.Set<ElectionCandidacy>().Add(candidacy);
}

public class BiographySectionRepository(DbContext dbContext) : IBiographySectionRepository
{
    public void Add(BiographySection section) => dbContext.Set<BiographySection>().Add(section);
}

public class PoliticalPositionRepository(DbContext dbContext) : IPoliticalPositionRepository
{
    public void Add(PoliticalPosition position) => dbContext.Set<PoliticalPosition>().Add(position);
}
