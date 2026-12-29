namespace AEI.Domain.Electoral;

/// <summary>
/// Partido político (MPLA, UNITA, FNLA, ...) — nome canónico do
/// DOMAIN_MODEL.md; mapeado à tabela legada "Parties".
/// </summary>
public class PoliticalParty
{
    public int Id { get; private set; }
    public string Acronym { get; private set; } = "";
    public string Name { get; private set; } = "";
    public DateTime? FoundedAt { get; private set; }

    private PoliticalParty() { }

    public PoliticalParty(string acronym, string name, DateTime? foundedAt = null)
    {
        Acronym = acronym;
        Name = name;
        FoundedAt = foundedAt;
    }
}
