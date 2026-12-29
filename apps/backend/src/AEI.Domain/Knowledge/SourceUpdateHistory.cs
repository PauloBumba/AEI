namespace AEI.Domain.Knowledge;

/// <summary>
/// Histórico de alterações de uma fonte — added|updated|removed|policy_change.
/// Trilha de proveniência do catálogo de fontes.
/// </summary>
public class SourceUpdateHistory
{
    public int Id { get; private set; }
    public int SourceId { get; private set; }
    public DataSource? Source { get; private set; }
    public DateTime At { get; private set; }
    public string ChangeType { get; private set; } = "";
    public string? Notes { get; private set; }

    private SourceUpdateHistory() { }

    public SourceUpdateHistory(int sourceId, string changeType, DateTime at,
        string? notes = null)
    {
        SourceId = sourceId;
        ChangeType = changeType;
        At = at;
        Notes = notes;
    }
}
