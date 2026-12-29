namespace AEI.Domain.Knowledge;

/// <summary>
/// Fonte de dados externa — proveniência obrigatória de claims e
/// documentos (DOMAIN_MODEL.md §4). Kind: official|news|social|document|survey.
/// </summary>
public class DataSource
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Kind { get; private set; } = "";
    public string? Url { get; private set; }
    public string? ReliabilityNote { get; private set; }
    public bool Active { get; private set; } = true;
    public ICollection<SourceUpdateHistory> UpdateHistory { get; private set; }
        = new List<SourceUpdateHistory>();

    private DataSource() { }

    public DataSource(string name, string kind, string? url = null,
        string? reliabilityNote = null, bool active = true)
    {
        Name = name;
        Kind = kind;
        Url = url;
        ReliabilityNote = reliabilityNote;
        Active = active;
    }

    /// <summary>Actualiza campos do catálogo — Name/Kind são a identidade editorial.</summary>
    public void Update(string? name, string? kind, string? url,
        string? reliabilityNote, bool active)
    {
        if (!string.IsNullOrWhiteSpace(name)) Name = name.Trim();
        if (!string.IsNullOrWhiteSpace(kind)) Kind = kind.Trim().ToLowerInvariant();
        Url = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        ReliabilityNote = string.IsNullOrWhiteSpace(reliabilityNote)
            ? null : reliabilityNote.Trim();
        Active = active;
    }
}
