using System.Text.Json;
using AEI.Application.Predictions.Ports;
using AEI.Domain.Predictions;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Services;

/// <summary>
/// Backtest + calibração do modelo preditivo — ports de
/// `apps/ai/backtest.py` e `apps/ai/calibrate.py`. Corre no fim de cada
/// `aei.predict.run` (não há fila própria no §3).
///
/// - Backtest: para cada eleição com PredictionRun E OfficialResults,
///   compara a última run com a quota oficial → BacktestResults
///   (mae|rmse|acc_top2). Divergência do script Python: o oficial é
///   agregado por candidatura via SUM(Votes)÷total (quota nacional) —
///   o join provincial do backtest.py comparava % provincial com a
///   estimativa nacional (bug).
/// - Calibração: recupera a componente "atenção" da última run
///   (att = (final − w·poll)/(1−w)) e mede MAE vs sondagem →
///   `poll_weight_suggestion` + `attention_poll_mae`. O predict.py lê
///   a sugestão (<90d) como w_poll calibrado.
/// </summary>
public sealed class PredictionBacktester(
    IPredictRunStore store,
    ILogger<PredictionBacktester> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await BacktestElectionsAsync(cancellationToken);
        await CalibrateAsync(cancellationToken);
        await store.SaveAsync(cancellationToken);
    }

    /// <summary>backtest.py — erro da última run vs resultado oficial.</summary>
    private async Task BacktestElectionsAsync(CancellationToken ct)
    {
        var electionIds = await store.GetElectionIdsWithRunsAndOfficialResultsAsync(ct);
        if (electionIds.Count == 0)
        {
            logger.LogDebug("Backtest: sem pares previsão×oficial — pendente");
            return;
        }

        foreach (var electionId in electionIds)
        {
            var run = await store.GetLatestRunForElectionAsync(electionId, ct);
            var official = await store.GetOfficialSharesAsync(electionId, ct);
            if (run == null || run.Estimates.Count == 0 || official.Count == 0)
                continue;

            var est = run.Estimates
                .Where(e => e.CandidacyId != null)
                .ToDictionary(e => e.CandidacyId!.Value,
                    e => (double)(e.PointEstimate ?? 0m));
            var cids = est.Keys.Union(official.Keys).ToList();
            if (cids.Count == 0) continue;

            var errs = cids
                .Select(c => Math.Abs(est.GetValueOrDefault(c) - official.GetValueOrDefault(c)))
                .ToList();
            var mae = errs.Average();
            var rmse = Math.Sqrt(errs.Average(e => e * e));
            var predTop2 = cids.OrderByDescending(c => est.GetValueOrDefault(c)).Take(2).ToHashSet();
            var actTop2 = cids.OrderByDescending(c => official.GetValueOrDefault(c)).Take(2).ToHashSet();
            var accTop2 = predTop2.Intersect(actTop2).Count() / 2.0;

            var details = JsonSerializer.Serialize(new
            {
                run_id = run.Id, n = cids.Count,
                at = DateTime.UtcNow.ToString("o"),
            });
            store.AddBacktest(new BacktestResult(run.ModelId, "mae",
                Math.Round(mae, 4), electionId, details));
            store.AddBacktest(new BacktestResult(run.ModelId, "rmse",
                Math.Round(rmse, 4), electionId, details));
            store.AddBacktest(new BacktestResult(run.ModelId, "acc_top2",
                Math.Round(accTop2, 4), electionId, details));

            logger.LogInformation(
                "Backtest eleição #{ElectionId}: run #{RunId} — MAE {Mae:F2}pp, " +
                "RMSE {Rmse:F2}pp, acc top2 {Acc:P0} ({N} candidatos)",
                electionId, run.Id, mae, rmse, accTop2, cids.Count);
        }
    }

    /// <summary>calibrate.py — w_poll sugerido por MAE(atenção, sondagem).</summary>
    private async Task CalibrateAsync(CancellationToken ct)
    {
        var run = await store.GetLatestRunAsync(ct);
        if (run == null || run.Estimates.Count == 0)
        {
            logger.LogDebug("Calibração: sem run com estimativas");
            return;
        }

        var poll = await store.GetLatestPollAsync(ct);
        if (poll == null)
        {
            logger.LogDebug("Calibração: sem sondagens — nada para calibrar");
            return;
        }

        // w0 usado na run — recuperado do InputSnapshot (mesmo do predict.py)
        var w0 = 0.0;
        try
        {
            if (!string.IsNullOrWhiteSpace(run.InputSnapshot))
            {
                using var doc = JsonDocument.Parse(run.InputSnapshot);
                if (doc.RootElement.TryGetProperty("poll_weight", out var w)
                    && w.ValueKind == JsonValueKind.Number)
                    w0 = w.GetDouble();
            }
        }
        catch (JsonException)
        {
            logger.LogDebug("Calibração: InputSnapshot da run #{RunId} inválido", run.Id);
        }
        if (w0 >= 0.999)
        {
            logger.LogDebug("Calibração: w_poll≈1 — atenção não recuperável");
            return;
        }

        var final = run.Estimates
            .Where(e => e.CandidacyId != null)
            .ToDictionary(e => e.CandidacyId!.Value,
                e => (double)(e.PointEstimate ?? 0m));
        var rawSum = poll.Results.Sum(r => r.Percentage);
        var pollPct = rawSum > 0
            ? poll.Results
                .Where(r => r.CandidacyId != null)
                .ToDictionary(r => r.CandidacyId!.Value,
                    r => (double)r.Percentage / rawSum * 100)
            : new Dictionary<int, double>();

        // att = (final − w0·poll)/(1−w0) — inverte o blend (sem circularidade)
        var cids = final.Keys.Union(pollPct.Keys).ToList();
        var errs = cids.Select(c =>
        {
            var att = (final.GetValueOrDefault(c) - w0 * pollPct.GetValueOrDefault(c)) / (1 - w0);
            return Math.Abs(att - pollPct.GetValueOrDefault(c));
        }).ToList();
        var mae = errs.Count > 0 ? errs.Average() : 0.0;
        var wSuggested = Math.Min(0.8, Math.Max(0.4, 0.4 + mae / 25.0));

        var details = JsonSerializer.Serialize(new
        {
            run_id = run.Id, survey_id = poll.SurveyId,
            w_used = Math.Round(w0, 3),
            mae_attention_vs_poll = Math.Round(mae, 2),
            n_candidates = cids.Count,
            at = DateTime.UtcNow.ToString("o"),
        });
        var electionId = run.ElectionId;
        store.AddBacktest(new BacktestResult(run.ModelId, "poll_weight_suggestion",
            Math.Round(wSuggested, 4), electionId, details));
        store.AddBacktest(new BacktestResult(run.ModelId, "attention_poll_mae",
            Math.Round(mae, 4), electionId, details));

        logger.LogInformation(
            "Calibração: run #{RunId} (w={W0:F2}) × sondagem #{SurveyId} — " +
            "MAE atenção×sondagem {Mae:F2}pp em {N} candidatos → w_poll sugerido {WSug:F2}",
            run.Id, w0, poll.SurveyId, mae, cids.Count, wSuggested);
    }
}
