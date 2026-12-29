namespace AEI.Domain.Electoral;

/// <summary>
/// Candidatura — participação de uma pessoa numa eleição (ficha de
/// boletim no schema legado "Candidates"). O modelo canónico separa
/// Person ≠ Candidacy; a ligação a Person entra com o contexto Knowledge.
/// </summary>
public class Candidacy
{
    public int Id { get; private set; }
    public string FullName { get; private set; } = "";
    public string? BallotName { get; private set; }
    public int? PartyId { get; private set; }
    public PoliticalParty? Party { get; private set; }
    public int? ElectionId { get; private set; }
    public Election? Election { get; private set; }

    private Candidacy() { }

    public Candidacy(string fullName, string? ballotName = null,
        int? partyId = null, int? electionId = null)
    {
        FullName = fullName;
        BallotName = ballotName;
        PartyId = partyId;
        ElectionId = electionId;
    }
}
