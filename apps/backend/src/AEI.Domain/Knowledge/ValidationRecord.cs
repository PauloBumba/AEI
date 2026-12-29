namespace AEI.Domain.Knowledge;

/// <summary>
/// Fila de validação humana — claim|extraction|publication|result.
/// Status: pending|approved|rejected|needs_review. Nada entra como
/// "verificado" sem passar por aqui (revisão humana obrigatória).
/// </summary>
public class ValidationRecord
{
    public int Id { get; private set; }
    public string EntityType { get; private set; } = "";
    public int EntityId { get; private set; }
    public string Status { get; private set; } = "pending";
    public string? Reviewer { get; private set; }
    public string? Notes { get; private set; }
    public DateTime ReviewedAt { get; private set; }

    private ValidationRecord() { }

    public ValidationRecord(string entityType, int entityId, DateTime reviewedAt,
        string status = "pending", string? reviewer = null, string? notes = null)
    {
        EntityType = entityType;
        EntityId = entityId;
        Status = status;
        Reviewer = reviewer;
        Notes = notes;
        ReviewedAt = reviewedAt;
    }

    /// <summary>Decisões de revisão humana — "pending" é estado inicial, não decisão.</summary>
    private static readonly HashSet<string> ReviewDecisions =
        new(StringComparer.OrdinalIgnoreCase) { "approved", "rejected", "needs_review" };

    /// <summary>Regista a decisão do revisor — imutável depois de decidido?</summary>
    /// <remarks>
    /// A fila editorial permite re-revisão (ex.: approved → needs_review se
    /// surgir evidência nova); cada revisão sobrescreve reviewer/notes/at.
    /// </remarks>
    public void Review(string status, string reviewer, string? notes = null)
    {
        var normalized = status?.Trim().ToLowerInvariant() ?? "";
        if (!ReviewDecisions.Contains(normalized))
            throw new ArgumentException(
                $"Decisão inválida '{status}'. Valores: approved|rejected|needs_review.");

        Status = normalized;
        Reviewer = reviewer;
        Notes = notes;
        ReviewedAt = DateTime.UtcNow;
    }
}
