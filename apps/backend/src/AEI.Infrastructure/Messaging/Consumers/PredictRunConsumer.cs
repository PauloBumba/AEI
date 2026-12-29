using System.Text.Json;
using AEI.Application.Common.Interfaces;
using AEI.Application.Messaging;
using AEI.Application.Messaging.Contracts;
using AEI.Application.Predictions.Ports;
using AEI.Domain.Predictions;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Messaging.Consumers;

/// <summary>
/// Worker `aei.predict.run` — execução do modelo preditivo
/// (EVENT_DRIVEN_ARCHITECTURE §3, "Worker analytics"). Port fiel do
/// `apps/ai/predict.py` v0.4.0 (metodologia ADR 0009, camada 2):
///
///   atenção ponderada por população + prior oficial 2022 onde falta
///   sinal + âncora de sondagem (w_poll calibrável via BacktestResults)
///   → PredictionRun + PredictionEstimate (sempre com intervalo) +
///   PredictionScenario — append-only, nunca resultado oficial.
///
/// - ElectionYear fora de [1900,2100] → DLQ;
/// - Sem dados → run escrita na mesma com zero estimates ("dados
///   insuficientes" é resultado válido — ADR 0009);
/// - ElectionId null se não houver eleição do ano (honesto);
/// - Idempotência Inbox por TaskId; falha liberta o claim.
/// </summary>
public sealed class PredictRunConsumer(
    IPredictRunStore store,
    IInboxStore inbox,
    AEI.Infrastructure.Services.PredictionBacktester backtester,
    ILogger<PredictRunConsumer> logger)
    : IConsumer<PredictRunTask>
{
    public const string ConsumerName = "predict-run";

    private const string ModelName = "aei-attention-v0";
    private const string ModelVersion = "0.4.0";
    private const int WindowDays = 7;
    private const int PriorYear = 2022;
    private const string Methodology =
        "score=Σ_prov share×pop/pop_total; " +
        "províncias sem sinal social → prior=resultado 2022; " +
        "blend com sondagem: w=min(0.65,sample/2000×recência); " +
        "fontes: ProvinceGuess×EntityLinks×Analyses×Population + PollingResults + OfficialResults2022";

    public async Task Consume(ConsumeContext<PredictRunTask> context)
    {
        var task = context.Message;
        if (task.ElectionYear is < 1900 or > 2100)
            throw new ArgumentException(
                $"PredictRunTask com ElectionYear inválido: {task.ElectionYear}");

        if (!await inbox.TryMarkProcessedAsync(
                task.TaskId, ConsumerName, context.CancellationToken))
        {
            logger.LogDebug("PredictRun: task {TaskId} já processada", task.TaskId);
            return;
        }

        try
        {
            await ProcessAsync(task, context.CancellationToken);
        }
        catch
        {
            await inbox.ReleaseAsync(task.TaskId, ConsumerName, context.CancellationToken);
            throw;
        }
    }

    /// <summary>Núcleo testável sem broker.</summary>
    public async Task ProcessAsync(
        PredictRunTask task, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var since = now.AddDays(-WindowDays);

        var model = await store.FindModelAsync(ModelName, ModelVersion, cancellationToken);
        if (model == null)
        {
            model = new AEI.Domain.Predictions.PredictionModel(
                ModelName, ModelVersion, Methodology, isActive: true);
            store.AddModel(model);
            await store.SaveAsync(cancellationToken);
        }

        var election = await store.FindElectionAsync(task.ElectionYear, cancellationToken);
        var candidacyNames = await store.GetCandidacyNamesAsync(cancellationToken);
        var candidacyByName = candidacyNames
            .GroupBy(kv => kv.Value.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First().Key);
        var populations = await store.GetProvincePopulationsAsync(cancellationToken);
        var totalPop = populations.Values.Sum();
        var signals = await store.GetAttentionSignalsAsync(since, cancellationToken);
        var prior = await store.GetPriorSharesAsync(PriorYear, cancellationToken);

        // atenção[prov][cid] = Σ engagement×(1+sentimento) — paridade predict.py
        var att = new Dictionary<string, Dictionary<int, double>>();
        var provTot = new Dictionary<string, double>();
        var pubsByCand = new Dictionary<int, HashSet<int>>();
        var provCountByCand = new Dictionary<int, HashSet<string>>();

        foreach (var s in signals)
        {
            if (!candidacyByName.TryGetValue(s.EntityReference.ToLowerInvariant(), out var cid))
                continue;
            var prov = s.ProvinceGuess.ToLowerInvariant();
            if (!populations.ContainsKey(prov)) continue;   // província desconhecida → ignora

            var weight = 1.0 + Math.Clamp(s.SentimentScore ?? 0.0, -1.0, 1.0);
            var score = s.Engagement * weight;
            if (!att.TryGetValue(prov, out var byCand))
                att[prov] = byCand = [];
            byCand[cid] = byCand.GetValueOrDefault(cid) + score;
            provTot[prov] = provTot.GetValueOrDefault(prov) + score;
            (pubsByCand.TryGetValue(cid, out var pubs)
                ? pubs : pubsByCand[cid] = []).Add(s.PublicationId);
            (provCountByCand.TryGetValue(cid, out var provs)
                ? provs : provCountByCand[cid] = []).Add(prov);
        }

        // score nacional = Σ_prov share[c,p] × peso_pop[p]
        // províncias SEM sinal social usam prior oficial (viés de cobertura)
        var scores = new Dictionary<int, double>();
        var priorUsed = new List<string>();
        foreach (var (prov, pop) in populations)
        {
            if (totalPop <= 0) break;
            var w = (double)pop / totalPop;
            if (att.TryGetValue(prov, out var byCand) && provTot.GetValueOrDefault(prov) > 0)
            {
                var tot = provTot[prov];
                foreach (var (cid, s) in byCand)
                    scores[cid] = scores.GetValueOrDefault(cid) + (s / tot) * w;
            }
            else if (prior.TryGetValue(prov, out var priorShares))
            {
                priorUsed.Add(prov);
                foreach (var (cid, share) in priorShares)
                    scores[cid] = scores.GetValueOrDefault(cid) + share * w;
            }
        }
        var totalScore = scores.Values.Sum();
        var attPct = totalScore > 0
            ? scores.ToDictionary(kv => kv.Key, kv => kv.Value / totalScore * 100)
            : new Dictionary<int, double>();

        // âncora: sondagem mais recente + peso calibrado por backtest
        var poll = await store.GetLatestPollAsync(cancellationToken);
        double wPoll = 0.0;
        string? pollInfo = null;
        var pollPct = new Dictionary<int, double>();
        if (poll != null)
        {
            var daysOld = Math.Max(0.0, (now - poll.FieldworkEnd).TotalSeconds / 86400);
            var recency = Math.Pow(0.5, daysOld / 180);           // meia-vida ~180 dias
            wPoll = Math.Min(0.65, (poll.SampleSize / 2000.0) * recency);
            var rawSum = poll.Results.Sum(r => r.Percentage);
            if (rawSum > 0)
                pollPct = poll.Results
                    .Where(r => r.CandidacyId != null)
                    .ToDictionary(r => r.CandidacyId!.Value, r => r.Percentage / rawSum * 100);
            pollInfo = $"{poll.SampleSize} entrevistas, campo até {poll.FieldworkEnd:yyyy-MM-dd}, w={wPoll:F2}";
        }

        var learned = await store.GetPollWeightSuggestionAsync(
            now.AddDays(-90), cancellationToken);
        if (learned != null)
        {
            wPoll = Math.Max(wPoll, Math.Min(0.8, learned.Value));
            pollInfo = (pollInfo ?? "sem sondagem") + $" · calibrado={learned.Value:F2}";
        }

        // blend final: w_poll×sondagem + (1−w_poll)×atenção
        var allCids = attPct.Keys.Union(pollPct.Keys).ToList();
        var finalPct = allCids.ToDictionary(
            cid => cid,
            cid => wPoll * pollPct.GetValueOrDefault(cid)
                + (1 - wPoll) * attPct.GetValueOrDefault(cid));
        var fsum = finalPct.Values.Sum();
        if (fsum > 0)
            foreach (var cid in finalPct.Keys.ToList())
                finalPct[cid] = finalPct[cid] / fsum * 100;

        var snapshot = JsonSerializer.Serialize(new
        {
            window_days = WindowDays,
            method = "pop-weighted attention + poll anchor",
            poll = pollInfo,
            poll_weight = Math.Round(wPoll, 3),
            provinces_with_data = att.Count,
            provinces_prior_2022 = priorUsed.Count,
            population_total = totalPop,
            limitations = "atenção≠voto; ProvinceGuess=estimativa IA; prior 2022 onde falta sinal; blend linear v0.4",
        });

        var run = new PredictionRun(model.Id, now, election?.Id, snapshot);
        store.AddRun(run);
        await store.SaveAsync(cancellationToken);   // corre GetId da run

        var ranked = finalPct
            .OrderByDescending(kv => kv.Value)
            .Select(kv => (CandidacyId: kv.Key, Pct: kv.Value))
            .ToList();
        foreach (var (cid, pct) in ranked)
        {
            var nPubs = pubsByCand.GetValueOrDefault(cid)?.Count ?? 0;
            var margin = Math.Max(5.0, 15.0 - Math.Min(10.0, nPubs / 150.0));
            var inPoll = pollPct.ContainsKey(cid) ? "sim" : "não";
            var note = nPubs < 100
                ? $"{nPubs} pubs/{provCountByCand.GetValueOrDefault(cid)?.Count ?? 0} prov; sondagem: {inPoll}; w_poll={wPoll:F2}; atenção≠voto"
                : $"{nPubs} publicações; calibração v0.3";
            store.AddEstimate(new PredictionEstimate(
                run.Id, (decimal)Math.Round(pct, 2), candidacyId: cid,
                lowerBound: (decimal)Math.Round(Math.Max(0, pct - margin), 2),
                upperBound: (decimal)Math.Round(Math.Min(100, pct + margin), 2),
                uncertaintyNote: note));
        }

        if (ranked.Count > 0)
        {
            var top = ranked[0].Pct;
            var p1 = ranked.Count > 1
                ? Math.Min(0.75, Math.Max(0.15, (top - 20) / 60))
                : 0.5;
            store.AddScenario(new PredictionScenario(
                run.Id, "Vitória no 1º turno",
                (decimal)Math.Round(p1, 2),
                $"líder com {top:F0}% estimado supera 50% efetivo"));
            store.AddScenario(new PredictionScenario(
                run.Id, "2º turno", (decimal)Math.Round(1 - p1 - 0.15, 2),
                "dois candidatos à frente disputam a 2ª volta"));
            store.AddScenario(new PredictionScenario(
                run.Id, "Resultado disputado/inesperado", 0.15m,
                "abstenção, eventos ou dados insuficientes invertem"));
        }

        await store.SaveAsync(cancellationToken);

        // backtest das eleições elegíveis + calibração poll_weight —
        // ports de backtest.py/calibrate.py; corre após cada run (§3
        // não tem fila própria para isto)
        await backtester.RunAsync(cancellationToken);

        logger.LogInformation(
            "PredictRun: run #{RunId} ({Model} v{Version}) — {Estimates} estimativas, " +
            "{Provs} provs c/ sinal, {Prior} c/ prior, w_poll={WPoll:F2}",
            run.Id, ModelName, ModelVersion, ranked.Count,
            att.Count, priorUsed.Count, wPoll);
    }
}
