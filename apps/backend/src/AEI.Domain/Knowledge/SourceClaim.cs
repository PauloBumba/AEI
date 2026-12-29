namespace AEI.Domain.Knowledge;

/// <summary>
/// Afirmação atribuída a uma fonte — toda afirmação tem proveniência
/// (DOMAIN_MODEL.md §4). VerificationStatus:
/// unverified|verified|disputed|rejected.
/// </summary>
public class SourceClaim
{
    public int Id { get; private set; }
    public int SourceId { get; private set; }
    public DataSource? Source { get; private set; }
    public string Claim { get; private set; } = "";
    public string? EntityType { get; private set; }
    public string? EntityReference { get; private set; }
    public string? TerritoryCode { get; private set; }
    public string VerificationStatus { get; private set; } = "unverified";
    public string? SourceReference { get; private set; }
    public DateTime CollectedAt { get; private set; }

    private SourceClaim() { }

    public SourceClaim(int sourceId, string claim, DateTime collectedAt,
        string? entityType = null, string? entityReference = null,
        string? territoryCode = null, string? sourceReference = null,
        string verificationStatus = "unverified")
    {
        SourceId = sourceId;
        Claim = claim;
        CollectedAt = collectedAt;
        EntityType = entityType;
        EntityReference = entityReference;
        TerritoryCode = territoryCode;
        SourceReference = sourceReference;
        VerificationStatus = verificationStatus;
    }
}
