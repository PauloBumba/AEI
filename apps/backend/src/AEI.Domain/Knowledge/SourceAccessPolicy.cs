namespace AEI.Domain.Knowledge;

/// <summary>
/// Política de acesso a uma fonte — public|requires_auth|restricted|prohibited.
/// Regista o parecer legal/técnico (TermsNote) e quando foi revisto.
/// Fonte "prohibited" não deve ser coletada — o coletores Python leem isto.
/// </summary>
public class SourceAccessPolicy
{
    public int Id { get; private set; }
    public int SourceId { get; private set; }
    public DataSource? Source { get; private set; }
    public string Policy { get; private set; } = "";
    public string? TermsNote { get; private set; }
    public DateTime? ReviewedAt { get; private set; }

    private SourceAccessPolicy() { }

    public SourceAccessPolicy(int sourceId, string policy, DateTime? reviewedAt = null,
        string? termsNote = null)
    {
        SourceId = sourceId;
        Policy = policy;
        TermsNote = termsNote;
        ReviewedAt = reviewedAt;
    }

    /// <summary>Nova decisão de política — ReviewedAt marca a revisão.</summary>
    public void Update(string policy, string? termsNote)
    {
        Policy = policy;
        TermsNote = string.IsNullOrWhiteSpace(termsNote) ? null : termsNote.Trim();
        ReviewedAt = DateTime.UtcNow;
    }
}
