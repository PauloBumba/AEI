using AEI.Application.Predictions.Ports;
using AEI.Domain.Predictions;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

/// <summary>Leitura do modelo preditivo — AsNoTracking + Include.</summary>
public sealed class PredictionRepository(AeiDbContext db) : IPredictionRepository
{
    public Task<PredictionRun?> GetLatestRunAsync(CancellationToken cancellationToken = default)
        => db.PredictionRuns.AsNoTracking()
            .Include(r => r.Model)
            .Include(r => r.Election)
            .Include(r => r.Estimates).ThenInclude(e => e.Candidacy).ThenInclude(c => c!.Party)
            .OrderByDescending(r => r.RunAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PredictionRun>> GetRecentRunsAsync(
        int take, CancellationToken cancellationToken = default)
        => await db.PredictionRuns.AsNoTracking()
            .Include(r => r.Model)
            .Include(r => r.Election)
            .Include(r => r.Estimates)
            .OrderByDescending(r => r.RunAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PredictionScenario>> GetScenariosAsync(
        int runId, CancellationToken cancellationToken = default)
        => await db.PredictionScenarios.AsNoTracking()
            .Where(s => s.RunId == runId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BacktestResult>> GetBacktestsAsync(
        CancellationToken cancellationToken = default)
        => await db.BacktestResults.AsNoTracking()
            .Include(b => b.Model)
            .Include(b => b.Election)
            .OrderByDescending(b => b.Id)
            .ToListAsync(cancellationToken);
}

/// <summary>Sondagens públicas — Include Results→Candidacy.</summary>
public sealed class PollingRepository(AeiDbContext db) : IPollingRepository
{
    public async Task<IReadOnlyList<PollingSurvey>> GetSurveysAsync(
        int take, CancellationToken cancellationToken = default)
        => await db.PollingSurveys.AsNoTracking()
            .Include(s => s.Results).ThenInclude(r => r.Candidacy)
            .OrderByDescending(s => s.FieldworkEnd)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<bool> CandidacyExistsAsync(
        int candidacyId, CancellationToken cancellationToken = default)
        => db.Candidacies.AsNoTracking().AnyAsync(
            c => c.Id == candidacyId, cancellationToken);

    public void Add(PollingSurvey survey) => db.PollingSurveys.Add(survey);
}
