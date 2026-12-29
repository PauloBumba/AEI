namespace AEI.Domain.People;

/// <summary>
/// Pessoa pública — candidato, líder, figura histórica (DOMAIN_MODEL.md
/// §2). Person ≠ Candidacy ≠ cargo: uma Person acumula participações,
/// mandatos e vínculos partidários ao longo da vida.
/// </summary>
public class Person
{
    public int Id { get; private set; }
    public string FullName { get; private set; } = "";
    public string? Slug { get; private set; }
    public DateTime? BirthDate { get; private set; }
    public string? Biography { get; private set; }

    public List<BiographySection> BiographySections { get; private set; } = [];
    public List<PoliticalPosition> Positions { get; private set; } = [];
    public List<Mandate> Mandates { get; private set; } = [];
    public List<PartyMembership> Memberships { get; private set; } = [];
    public List<ElectionCandidacy> Candidacies { get; private set; } = [];

    private Person() { }

    public Person(string fullName, string? slug = null,
        DateTime? birthDate = null, string? biography = null)
    {
        FullName = fullName;
        Slug = slug;
        BirthDate = birthDate;
        Biography = biography;
    }
}
