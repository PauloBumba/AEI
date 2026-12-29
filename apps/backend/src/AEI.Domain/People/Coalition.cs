using AEI.Domain.Electoral;

namespace AEI.Domain.People;

/// <summary>
/// Coligação eleitoral — junção de partidos numa Election
/// (DOMAIN_MODEL.md §2).
/// </summary>
public class Coalition
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public int? ElectionId { get; private set; }
    public Election? Election { get; private set; }
    public List<CoalitionMember> Members { get; private set; } = [];

    private Coalition() { }

    public Coalition(string name, int? electionId = null)
    {
        Name = name;
        ElectionId = electionId;
    }
}
