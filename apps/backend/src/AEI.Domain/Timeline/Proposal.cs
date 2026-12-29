using AEI.Domain.Electoral;

namespace AEI.Domain.Timeline;

/// <summary>
/// Proposta/programa eleitoral ligado a candidato (ficha de boletim),
/// partido ou eleição, com fonte (DOMAIN_MODEL.md §4). As afirmações
/// individuais ligam-se via ProposalClaim → SourceClaim.
/// </summary>
public class Proposal
{
    public int Id { get; private set; }
    public int? CandidateId { get; private set; }
    public Candidacy? Candidate { get; private set; }
    public int? PartyId { get; private set; }
    public PoliticalParty? Party { get; private set; }
    public int? ElectionId { get; private set; }
    public Election? Election { get; private set; }
    public string Title { get; private set; } = "";
    public string? Content { get; private set; }
    public string? SourceReference { get; private set; }
    public List<ProposalClaim> Claims { get; private set; } = [];

    private Proposal() { }

    public Proposal(string title,
        int? candidateId = null, int? partyId = null, int? electionId = null,
        string? content = null, string? sourceReference = null)
    {
        Title = title;
        CandidateId = candidateId;
        PartyId = partyId;
        ElectionId = electionId;
        Content = content;
        SourceReference = sourceReference;
    }
}
