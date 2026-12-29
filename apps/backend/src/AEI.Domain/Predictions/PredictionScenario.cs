namespace AEI.Domain.Predictions;

/// <summary>
/// Cenário de uma prediction run (base|otimista|pessimista) — sempre
/// com probabilidade declarada; nunca resultado oficial.
/// </summary>
public class PredictionScenario
{
    public int Id { get; private set; }
    public int RunId { get; private set; }
    public PredictionRun? Run { get; private set; }
    public string Name { get; private set; } = "";
    public string? Assumptions { get; private set; }
    public decimal? Probability { get; private set; }

    private PredictionScenario() { }

    public PredictionScenario(int runId, string name, decimal? probability,
        string? assumptions = null)
    {
        RunId = runId;
        Name = name;
        Probability = probability;
        Assumptions = assumptions;
    }
}
