namespace AEI.Domain.Research;

/// <summary>
/// Resposta persistida — ModelVersion regista a cadeia que a produziu
/// (aei-structured-v1, aei-rag-v1+llm:{provider}, aei-signals-v1...).
/// </summary>
public class ResearchAnswer
{
    public int Id { get; private set; }
    public int QueryId { get; private set; }
    public ResearchQuery? Query { get; private set; }
    public string Answer { get; private set; } = "";
    public string? ModelVersion { get; private set; }
    public DateTime AnsweredAt { get; private set; }

    public List<ResearchCitation> Citations { get; private set; } = [];

    private ResearchAnswer() { }

    public ResearchAnswer(int queryId, string answer, DateTime answeredAt,
        string? modelVersion = null)
    {
        QueryId = queryId;
        Answer = answer;
        AnsweredAt = answeredAt;
        ModelVersion = modelVersion;
    }

    /// <summary>Constrói a resposta pendurada na query — o EF resolve o FK no save.</summary>
    public ResearchAnswer(ResearchQuery query, string answer, DateTime answeredAt,
        string? modelVersion = null)
        : this(query.Id, answer, answeredAt, modelVersion)
    {
        Query = query;
    }
}
