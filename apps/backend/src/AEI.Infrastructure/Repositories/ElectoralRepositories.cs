using AEI.Application.Electoral.Ports;
using AEI.Domain.Electoral;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public class ProvinceRepository(DbContext dbContext) : IProvinceRepository
{
    public async Task<IReadOnlyList<Province>> GetAllAsync(CancellationToken cancellationToken = default)
        => await dbContext.Set<Province>().AsNoTracking().ToListAsync(cancellationToken);
}

public class ElectionRepository(DbContext dbContext) : IElectionRepository
{
    public async Task<IReadOnlyList<Election>> GetAllAsync(CancellationToken cancellationToken = default)
        => await dbContext.Set<Election>().AsNoTracking().ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => dbContext.Set<Election>().AnyAsync(e => e.Id == id, cancellationToken);
}

public class PartyRepository(DbContext dbContext) : IPartyRepository
{
    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => dbContext.Set<PoliticalParty>().AnyAsync(p => p.Id == id, cancellationToken);
}

public class CandidacyRepository(DbContext dbContext) : ICandidacyRepository
{
    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => dbContext.Set<Candidacy>().AnyAsync(c => c.Id == id, cancellationToken);
}

public class ElectoralResultRepository(DbContext dbContext) : IElectoralResultRepository
{
    public async Task<IReadOnlyList<ElectoralResult>> GetResultsAsync(
        int? electionId = null,
        int? provinceId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<ElectoralResult>()
            .AsNoTracking()
            .Include(r => r.Candidacy)!
            .ThenInclude(c => c!.Party)
            .Include(r => r.Province)
            .AsQueryable();

        if (electionId is not null)
            query = query.Where(r => r.ElectionId == electionId);
        if (provinceId is not null)
            query = query.Where(r => r.ProvinceId == provinceId);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ElectoralResult>> GetCurrentResultsAsync(
        int electionId, CancellationToken cancellationToken = default)
    {
        // "Corrente" = não foi substituída por nenhuma outra versão.
        // A mais recente por grupo (ProvinceId, CandidacyId, Round,
        // VoteCategory) é a que nenhum SupersedesId aponta.
        var supersededIds = dbContext.Set<ElectoralResult>()
            .Where(r => r.ElectionId == electionId && r.SupersedesId != null)
            .Select(r => r.SupersedesId!.Value);

        return await dbContext.Set<ElectoralResult>()
            .AsNoTracking()
            .Where(r => r.ElectionId == electionId && !supersededIds.Contains(r.Id))
            .ToListAsync(cancellationToken);
    }

    public void Add(ElectoralResult result)
        => dbContext.Set<ElectoralResult>().Add(result);
}
