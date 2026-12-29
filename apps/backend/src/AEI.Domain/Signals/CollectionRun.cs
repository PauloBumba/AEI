namespace AEI.Domain.Signals;

/// <summary>
/// Registo de uma corrida do pipeline de recolha — estado da ingestão
/// para o dashboard (running|ok|failed|requires_credentials).
/// </summary>
public class CollectionRun
{
    public int Id { get; private set; }
    public int PlatformId { get; private set; }
    public SocialPlatform? Platform { get; private set; }
    public string CollectorName { get; private set; } = "";
    public int? TargetId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public string Status { get; private set; } = "running";
    public int ItemsCollected { get; private set; }
    public int ItemsRejected { get; private set; }
    public string? Error { get; private set; }
    public string? CorrelationId { get; private set; }

    private CollectionRun() { }

    public CollectionRun(int platformId, string collectorName, DateTime startedAt,
        int? targetId = null, DateTime? finishedAt = null, string status = "running",
        int itemsCollected = 0, int itemsRejected = 0,
        string? error = null, string? correlationId = null)
    {
        PlatformId = platformId;
        CollectorName = collectorName;
        StartedAt = startedAt;
        TargetId = targetId;
        FinishedAt = finishedAt;
        Status = status;
        ItemsCollected = itemsCollected;
        ItemsRejected = itemsRejected;
        Error = error;
        CorrelationId = correlationId;
    }

    /// <summary>
    /// Fecha uma corrida em curso — status terminal
    /// ok|failed|requires_credentials; running não é terminal.
    /// </summary>
    public void Complete(string status, int itemsCollected, int itemsRejected,
        string? error = null)
    {
        if (Status != "running")
            throw new InvalidOperationException(
                $"Corrida já está '{Status}' — só corridas 'running' podem ser fechadas.");
        Status = status;
        FinishedAt = DateTime.UtcNow;
        ItemsCollected = itemsCollected;
        ItemsRejected = itemsRejected;
        Error = string.IsNullOrWhiteSpace(error) ? null : error.Trim();
    }
}
