using AEI.Domain.Electoral;

namespace AEI.Domain.People;

/// <summary>Partido membro de uma coligação (DOMAIN_MODEL.md §2).</summary>
public class CoalitionMember
{
    public int Id { get; private set; }
    public int CoalitionId { get; private set; }
    public Coalition? Coalition { get; private set; }
    public int PartyId { get; private set; }
    public PoliticalParty? Party { get; private set; }

    private CoalitionMember() { }

    public CoalitionMember(int coalitionId, int partyId)
    {
        CoalitionId = coalitionId;
        PartyId = partyId;
    }
}
