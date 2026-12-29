namespace AEI.Domain.Predictions;

/// <summary>
/// Resultado de backtest de um modelo contra eleição oficial —
/// métrica (mae|rmse|accuracy|...) + valor + detalhes. É a evidência
/// de calibração do modelo preditivo.
/// </summary>
public class BacktestResult
{
    public int Id { get; private set; }
    public int ModelId { get; private set; }
    public PredictionModel? Model { get; private set; }
    public int? ElectionId { get; private set; }
    public AEI.Domain.Electoral.Election? Election { get; private set; }
    public string Metric { get; private set; } = "";
    public double? Value { get; private set; }
    public string? Details { get; private set; }

    private BacktestResult() { }

    public BacktestResult(int modelId, string metric, double? value,
        int? electionId = null, string? details = null)
    {
        ModelId = modelId;
        Metric = metric;
        Value = value;
        ElectionId = electionId;
        Details = details;
    }
}
