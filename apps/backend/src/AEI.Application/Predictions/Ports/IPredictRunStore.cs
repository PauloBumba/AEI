using AEI.Domain.Electoral;
using AEI.Domain.Predictions;

namespace AEI.Application.Predictions.Ports;

/// <summary>
/// Sinal de atenção bruto por (publicação, província, candidatura) —
/// entrada do modelo aei-attention-v0. Engagement já calculado
/// (likes+comments+shares×2+views/100); SentimentScore = score da
/// ContentAnalysis "sentiment" mais recente (null → peso 1.0 neutro,
/// como no predict.py de referência).
/// </summary>
public sealed record AttentionSignal(
    int PublicationId, string ProvinceGuess, string EntityReference,
    double Engagement, double? SentimentScore);

/// <summary>Âncora de sondagem — sondagem mais recente + resultados.</summary>
public sealed record PollAnchor(
    int SurveyId, int SampleSize, DateTime FieldworkEnd,
    IReadOnlyList<(int? CandidacyId, double Percentage)> Results);

/// <summary>
/// Persistência do worker `aei.predict.run` — dados de entrada do
/// modelo (atenção, prior 2022, sondagens, população) + escrita
/// append-only da run (model/run/estimates/scenarios).
/// </summary>
public interface IPredictRunStore
{
    Task<PredictionModel?> FindModelAsync(
        string name, string version, CancellationToken cancellationToken = default);

    void AddModel(PredictionModel model);

    Task<Election?> FindElectionAsync(
        int year, CancellationToken cancellationToken = default);

    /// <summary>Mapa CandidacyId → FullName (EntityReference das links é o nome).</summary>
    Task<Dictionary<int, string>> GetCandidacyNamesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Nome da província (lower) → população; só com Population preenchida.</summary>
    Task<Dictionary<string, long>> GetProvincePopulationsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sinais de atenção na janela [since, now): publicações com
    /// ProvinceGuess + link candidate, engajamento e sentimento
    /// (análise "sentiment" mais recente; preferência devin-swe2-dev,
    /// como no predict.py de referência).
    /// </summary>
    Task<List<AttentionSignal>> GetAttentionSignalsAsync(
        DateTime since, CancellationToken cancellationToken = default);

    /// <summary>
    /// Prior eleitoral: partilha oficial por província (lower) →
    /// CandidacyId → percentagem (já normalizada a soma 1 por província).
    /// </summary>
    Task<Dictionary<string, Dictionary<int, double>>> GetPriorSharesAsync(
        int electionYear, CancellationToken cancellationToken = default);

    /// <summary>Sondagem mais recente por FieldworkEnd (com resultados).</summary>
    Task<PollAnchor?> GetLatestPollAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sugestão calibrada de peso de sondagem (BacktestResults
    /// metric='poll_weight_suggestion' com Details.at &gt;= since).
    /// </summary>
    Task<double?> GetPollWeightSuggestionAsync(
        DateTime since, CancellationToken cancellationToken = default);

    /// <summary>
    /// Última PredictionRun (com Estimates) — entrada da calibração
    /// poll_weight (port do calibrate.py).
    /// </summary>
    Task<PredictionRun?> GetLatestRunAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// ElectionIds que têm PredictionRun E OfficialResults — alvos do
    /// backtest (port do backtest.py).
    /// </summary>
    Task<List<int>> GetElectionIdsWithRunsAndOfficialResultsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Última run de uma eleição (com Estimates).</summary>
    Task<PredictionRun?> GetLatestRunForElectionAsync(
        int electionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Quota nacional oficial por candidatura: SUM(Votes) da eleição ÷
    /// total de votos × 100. Vazio se não houver votos (honesto —
    /// nunca estimar oficial a partir de percentagens provinciais).
    /// </summary>
    Task<Dictionary<int, double>> GetOfficialSharesAsync(
        int electionId, CancellationToken cancellationToken = default);

    void AddBacktest(BacktestResult result);

    void AddRun(PredictionRun run);
    void AddEstimate(PredictionEstimate estimate);
    void AddScenario(PredictionScenario scenario);
    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}
