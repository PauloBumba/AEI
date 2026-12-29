namespace AEI.Domain.Knowledge;

/// <summary>
/// Execução de coleta de uma fonte — auditoria operacional do pipeline
/// de ingestão documental (itens coletados, erro, estado).
/// </summary>
public class SourceCollection
{
    public int Id { get; private set; }
    public int SourceId { get; private set; }
    public DataSource? Source { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public int ItemsCollected { get; private set; }
    public string? Status { get; private set; }
    public string? Error { get; private set; }

    private SourceCollection() { }

    public SourceCollection(int sourceId, DateTime startedAt,
        DateTime? finishedAt = null, int itemsCollected = 0,
        string? status = null, string? error = null)
    {
        SourceId = sourceId;
        StartedAt = startedAt;
        FinishedAt = finishedAt;
        ItemsCollected = itemsCollected;
        Status = status;
        Error = error;
    }
}
