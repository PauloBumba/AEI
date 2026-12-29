namespace AEI.Domain.People;

/// <summary>
/// Secção biográfica com fonte — formação, carreira, obras...
/// (DOMAIN_MODEL.md §2/§4: toda afirmação tem fonte).
/// </summary>
public class BiographySection
{
    public int Id { get; private set; }
    public int PersonId { get; private set; }
    public Person? Person { get; private set; }
    public string Section { get; private set; } = "";
    public string Content { get; private set; } = "";
    public string? SourceReference { get; private set; }

    private BiographySection() { }

    public BiographySection(int personId, string section, string content,
        string? sourceReference = null)
    {
        PersonId = personId;
        Section = section;
        Content = content;
        SourceReference = sourceReference;
    }
}
