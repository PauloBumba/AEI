namespace AEI.Domain.Predictions;

/// <summary>Modelo preditivo versionado (nome+versão+metodologia).</summary>
public class PredictionModel
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Version { get; private set; } = "";
    public string Methodology { get; private set; } = "";
    public bool IsActive { get; private set; }

    private PredictionModel() { }

    public PredictionModel(string name, string version, string methodology, bool isActive)
    {
        Name = name;
        Version = version;
        Methodology = methodology;
        IsActive = isActive;
    }
}
