using AEI.Domain.Knowledge;

namespace AEI.Domain.Timeline;

/// <summary>
/// Liga uma Proposal a uma SourceClaim — cada afirmação da proposta
/// tem proveniência obrigatória (DOMAIN_MODEL.md §4/§8).
/// </summary>
public class ProposalClaim
{
    public int Id { get; private set; }
    public int ProposalId { get; private set; }
    public Proposal? Proposal { get; private set; }
    public int SourceClaimId { get; private set; }
    public SourceClaim? SourceClaim { get; private set; }

    private ProposalClaim() { }

    public ProposalClaim(int proposalId, int sourceClaimId)
    {
        ProposalId = proposalId;
        SourceClaimId = sourceClaimId;
    }
}
