using AEI.Domain.Electoral;

namespace AEI.Domain.People;

/// <summary>
/// Vínculo temporal pessoa↔partido (DOMAIN_MODEL.md §2) — a mesma
/// pessoa pode estar em partidos diferentes em períodos diferentes.
/// </summary>
public class PartyMembership
{
    public int Id { get; private set; }
    public int PersonId { get; private set; }
    public Person? Person { get; private set; }
    public int PartyId { get; private set; }
    public PoliticalParty? Party { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public string? Role { get; private set; }

    private PartyMembership() { }

    public PartyMembership(int personId, int partyId,
        DateTime? startedAt = null, DateTime? endedAt = null,
        string? role = null)
    {
        PersonId = personId;
        PartyId = partyId;
        StartedAt = startedAt;
        EndedAt = endedAt;
        Role = role;
    }
}
