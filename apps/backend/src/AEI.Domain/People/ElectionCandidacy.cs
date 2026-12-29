using AEI.Domain.Electoral;

namespace AEI.Domain.People;

/// <summary>
/// Candidatura formal — Person participando numa Election com estado
/// (DOMAIN_MODEL.md §2). No schema legado esta tabela chama-se
/// "Candidacies"; o nome Candidacy já está ocupado pela ficha de
/// boletim (tabela "Candidates") — daí ElectionCandidacy.
/// Status: registered|approved|rejected|elected|withdrawn.
/// </summary>
public class ElectionCandidacy
{
    public int Id { get; private set; }
    public int PersonId { get; private set; }
    public Person? Person { get; private set; }
    public int ElectionId { get; private set; }
    public Election? Election { get; private set; }
    public int? PartyId { get; private set; }
    public PoliticalParty? Party { get; private set; }
    public int? CoalitionId { get; private set; }
    public Coalition? Coalition { get; private set; }
    public string Status { get; private set; } = "registered";

    private ElectionCandidacy() { }

    public ElectionCandidacy(int personId, int electionId, string status = "registered",
        int? partyId = null, int? coalitionId = null)
    {
        PersonId = personId;
        ElectionId = electionId;
        Status = status;
        PartyId = partyId;
        CoalitionId = coalitionId;
    }
}
