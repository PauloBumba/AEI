using AEI.Domain.Electoral;

namespace AEI.Domain.People;

/// <summary>
/// Cargo público exercido com período — uma pessoa acumula mandatos
/// ao longo da vida (DOMAIN_MODEL.md §2).
/// </summary>
public class Mandate
{
    public int Id { get; private set; }
    public int PersonId { get; private set; }
    public Person? Person { get; private set; }
    public string Office { get; private set; } = ""; // presidente|deputado|governador|...
    public string? TerritoryCode { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public int? ElectionId { get; private set; }
    public Election? Election { get; private set; }

    private Mandate() { }

    public Mandate(int personId, string office,
        DateTime? startedAt = null, DateTime? endedAt = null,
        string? territoryCode = null, int? electionId = null)
    {
        PersonId = personId;
        Office = office;
        StartedAt = startedAt;
        EndedAt = endedAt;
        TerritoryCode = territoryCode;
        ElectionId = electionId;
    }
}
