using AEI.Domain.Electoral;
using AEI.Domain.Knowledge;
using AEI.Domain.People;

namespace AEI.Domain.Timeline;

/// <summary>
/// Declaração pública — discurso, entrevista, debate — ligada a uma
/// fonte (DOMAIN_MODEL.md §4). Liga-se a Person, à ficha de boletim
/// (Candidacy = tabela Candidates) e/ou a uma DataSource.
/// </summary>
public class PublicStatement
{
    public int Id { get; private set; }
    public int? PersonId { get; private set; }
    public Person? Person { get; private set; }
    public int? CandidateId { get; private set; }
    public Candidacy? Candidate { get; private set; }
    public int? SourceId { get; private set; }
    public DataSource? Source { get; private set; }
    public DateTime? Date { get; private set; }
    public string Statement { get; private set; } = "";
    public string? SourceReference { get; private set; }

    private PublicStatement() { }

    public PublicStatement(string statement,
        DateTime? date = null, int? personId = null,
        int? candidateId = null, int? sourceId = null,
        string? sourceReference = null)
    {
        Statement = statement;
        Date = date;
        PersonId = personId;
        CandidateId = candidateId;
        SourceId = sourceId;
        SourceReference = sourceReference;
    }
}
