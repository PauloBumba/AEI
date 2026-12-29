using System.Text.Json;
using AEI.Application.Predictions.Ports;
using AEI.Domain.Electoral;
using AEI.Domain.Predictions;
using AEI.Domain.Signals;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

public sealed class PredictRunStore(AeiDbContext db) : IPredictRunStore
{
    private const string SentimentPreferredModel = "devin-swe2-dev";

    public Task<PredictionModel?> FindModelAsync(
        string name, string version, CancellationToken cancellationToken = default)
        => db.PredictionModels.AsNoTracking()
            .FirstOrDefaultAsync(m => m.Name == name && m.Version == version, cancellationToken);

    public void AddModel(PredictionModel model) => db.PredictionModels.Add(model);

    public Task<Election?> FindElectionAsync(
        int year, CancellationToken cancellationToken = default)
        => db.Elections.AsNoTracking()
            .Where(e => e.Year == year)
            .OrderBy(e => e.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<Dictionary<int, string>> GetCandidacyNamesAsync(
        CancellationToken cancellationToken = default)
        => await db.Candidacies.AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.FullName, cancellationToken);

    public async Task<Dictionary<string, long>> GetProvincePopulationsAsync(
        CancellationToken cancellationToken = default)
        => await db.Provinces.AsNoTracking()
            .Where(p => p.Population != null)
            .ToDictionaryAsync(
                p => p.Name.ToLowerInvariant(), p => p.Population!.Value,
                cancellationToken);

    public async Task<List<AttentionSignal>> GetAttentionSignalsAsync(
        DateTime since, CancellationToken cancellationToken = default)
    {
        var rows = await (
            from l in db.PublicationEntityLinks.AsNoTracking()
            join p in db.SocialPublications.AsNoTracking()
                on l.PublicationId equals p.Id
            where l.EntityType == "candidate"
                && p.PublishedAt >= since
                && p.PublishedAt != null
                && p.ProvinceGuess != null
            select new
            {
                l.PublicationId,
                ProvinceGuess = p.ProvinceGuess!,
                l.EntityReference,
                Engagement = (p.Likes ?? 0) + (p.Comments ?? 0)
                    + (p.Shares ?? 0) * 2 + (p.Views ?? 0) / 100.0,
            }).ToListAsync(cancellationToken);
        if (rows.Count == 0) return [];

        // Sentimento: análise "sentiment" mais recente por publicação —
        // preferência ao modelo devin-swe2-dev (paridade predict.py).
        var pubIds = rows.Select(r => r.PublicationId).Distinct().ToList();
        var analyses = await db.ContentAnalyses.AsNoTracking()
            .Where(a => pubIds.Contains(a.PublicationId)
                && a.AnalysisType == "sentiment")
            .ToListAsync(cancellationToken);

        var sentiment = analyses
            .GroupBy(a => a.PublicationId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(a => a.ModelVersion == SentimentPreferredModel ? 0 : 1)
                      .ThenByDescending(a => a.AnalyzedAt)
                      .First()
                      .ResultJson);

        return rows.Select(r => new AttentionSignal(
            r.PublicationId, r.ProvinceGuess, r.EntityReference, r.Engagement,
            sentiment.TryGetValue(r.PublicationId, out var json)
                ? ExtractScore(json) : null)).ToList();
    }

    public async Task<Dictionary<string, Dictionary<int, double>>> GetPriorSharesAsync(
        int electionYear, CancellationToken cancellationToken = default)
    {
        var rows = await (
            from r in db.ElectoralResults.AsNoTracking()
            join e in db.Elections.AsNoTracking() on r.ElectionId equals e.Id
            join p in db.Provinces.AsNoTracking() on r.ProvinceId equals p.Id
            join c in db.Candidacies.AsNoTracking() on r.CandidacyId equals c.Id
            where e.Year == electionYear && r.Percentage != null
            select new { Province = p.Name.ToLowerInvariant(), r.CandidacyId, r.Percentage })
            .ToListAsync(cancellationToken);

        var prior = new Dictionary<string, Dictionary<int, double>>();
        foreach (var g in rows.GroupBy(r => r.Province))
        {
            var sums = g.GroupBy(r => r.CandidacyId!.Value)
                .ToDictionary(x => x.Key, x => x.Sum(r => (double)r.Percentage!.Value));
            var total = sums.Values.Sum();
            if (total <= 0) continue;
            prior[g.Key] = sums.ToDictionary(kv => kv.Key, kv => kv.Value / total);
        }
        return prior;
    }

    public async Task<PollAnchor?> GetLatestPollAsync(
        CancellationToken cancellationToken = default)
    {
        var survey = await db.PollingSurveys.AsNoTracking()
            .Include(s => s.Results)
            .OrderByDescending(s => s.FieldworkEnd)
            .FirstOrDefaultAsync(cancellationToken);
        if (survey == null) return null;

        return new PollAnchor(
            survey.Id, survey.SampleSize, survey.FieldworkEnd,
            survey.Results
                .Where(r => r.CandidacyId != null)
                .Select(r => ((int?)r.CandidacyId, (double)r.Percentage))
                .ToList());
    }

    public async Task<double?> GetPollWeightSuggestionAsync(
        DateTime since, CancellationToken cancellationToken = default)
    {
        var rows = await db.BacktestResults.AsNoTracking()
            .Where(b => b.Metric == "poll_weight_suggestion")
            .OrderByDescending(b => b.Id)
            .ToListAsync(cancellationToken);

        foreach (var b in rows)
        {
            if (b.Details == null || b.Value == null) continue;
            try
            {
                using var doc = JsonDocument.Parse(b.Details);
                if (doc.RootElement.TryGetProperty("at", out var at)
                    && at.TryGetDateTime(out var atDate) && atDate >= since)
                    return b.Value;
            }
            catch (JsonException) { }
        }
        return null;
    }

    public Task<PredictionRun?> GetLatestRunAsync(
        CancellationToken cancellationToken = default)
        => db.PredictionRuns.AsNoTracking()
            .Include(r => r.Estimates)
            .OrderByDescending(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<List<int>> GetElectionIdsWithRunsAndOfficialResultsAsync(
        CancellationToken cancellationToken = default)
        => await db.PredictionRuns.AsNoTracking()
            .Where(r => r.ElectionId != null)
            .Select(r => r.ElectionId!.Value)
            .Distinct()
            .Where(id => db.ElectoralResults.Any(er => er.ElectionId == id))
            .ToListAsync(cancellationToken);

    public Task<PredictionRun?> GetLatestRunForElectionAsync(
        int electionId, CancellationToken cancellationToken = default)
        => db.PredictionRuns.AsNoTracking()
            .Include(r => r.Estimates)
            .Where(r => r.ElectionId == electionId)
            .OrderByDescending(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<Dictionary<int, double>> GetOfficialSharesAsync(
        int electionId, CancellationToken cancellationToken = default)
    {
        var rows = await db.ElectoralResults.AsNoTracking()
            .Where(r => r.ElectionId == electionId
                && r.CandidacyId != null && r.Votes != null)
            .GroupBy(r => r.CandidacyId!.Value)
            .Select(g => new { CandidacyId = g.Key, Votes = g.Sum(r => r.Votes!.Value) })
            .ToListAsync(cancellationToken);

        var total = rows.Sum(x => (double)x.Votes);
        return total > 0
            ? rows.ToDictionary(x => x.CandidacyId, x => x.Votes / total * 100)
            : [];
    }

    public void AddBacktest(BacktestResult result) => db.BacktestResults.Add(result);

    public void AddRun(PredictionRun run) => db.PredictionRuns.Add(run);
    public void AddEstimate(PredictionEstimate estimate) => db.PredictionEstimates.Add(estimate);
    public void AddScenario(PredictionScenario scenario) => db.PredictionScenarios.Add(scenario);

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);

    private static double? ExtractScore(string? resultJson)
    {
        if (string.IsNullOrWhiteSpace(resultJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(resultJson);
            if (doc.RootElement.TryGetProperty("score", out var score)
                && score.ValueKind == JsonValueKind.Number)
                return score.GetDouble();
        }
        catch (JsonException) { }
        return null;
    }
}
