using AEI.Domain.Predictions;

namespace AEI.Application.Predictions.Ports;

/// <summary>
/// Leitura do modelo preditivo — runs, estimativas (com incerteza),
/// cenários e backtests. Previsões NUNCA são resultados oficiais.
/// </summary>
public interface IPredictionRepository
{
    /// <summary>Run mais recente com Model + Election + Estimates→Candidacy→Party.</summary>
    Task<PredictionRun?> GetLatestRunAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PredictionRun>> GetRecentRunsAsync(
        int take, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PredictionScenario>> GetScenariosAsync(
        int runId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BacktestResult>> GetBacktestsAsync(
        CancellationToken cancellationToken = default);
}

/// <summary>Sondagens públicas — âncora de calibração das previsões.</summary>
public interface IPollingRepository
{
    Task<IReadOnlyList<PollingSurvey>> GetSurveysAsync(
        int take, CancellationToken cancellationToken = default);

    /// <summary>Candidacy existe? (validação de resultados de sondagem)</summary>
    Task<bool> CandidacyExistsAsync(int candidacyId, CancellationToken cancellationToken = default);

    /// <summary>Persiste sondagem + resultados (Results via navegação).</summary>
    void Add(PollingSurvey survey);
}
