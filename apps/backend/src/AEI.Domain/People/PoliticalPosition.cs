namespace AEI.Domain.People;

/// <summary>
/// Posição/declaração política atribuída e datada, com fonte
/// (DOMAIN_MODEL.md §2). Não é o mesmo que PublicStatement (discurso/
/// entrevista) — é a posição programática declarada.
/// </summary>
public class PoliticalPosition
{
    public int Id { get; private set; }
    public int PersonId { get; private set; }
    public Person? Person { get; private set; }
    public string Position { get; private set; } = "";
    public string? Statement { get; private set; }
    public DateTime? DeclaredAt { get; private set; }
    public string? SourceReference { get; private set; }

    private PoliticalPosition() { }

    public PoliticalPosition(int personId, string position,
        DateTime? declaredAt = null, string? statement = null,
        string? sourceReference = null)
    {
        PersonId = personId;
        Position = position;
        DeclaredAt = declaredAt;
        Statement = statement;
        SourceReference = sourceReference;
    }
}
