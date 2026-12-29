namespace AEI.Domain.Predictions;

/// <summary>Execução datada de um modelo preditivo.</summary>
public class PredictionRun
{
    public int Id { get; private set; }
    public int ModelId { get; private set; }
    public PredictionModel? Model { get; private set; }
    public int? ElectionId { get; private set; }
    public AEI.Domain.Electoral.Election? Election { get; private set; }
    public DateTime RunAt { get; private set; }
    public string? InputSnapshot { get; private set; }

    public List<PredictionEstimate> Estimates { get; private set; } = [];

    private PredictionRun() { }

    public PredictionRun(int modelId, DateTime runAt, int? electionId = null,
        string? inputSnapshot = null)
    {
        ModelId = modelId;
        RunAt = runAt;
        ElectionId = electionId;
        InputSnapshot = inputSnapshot;
    }
}
