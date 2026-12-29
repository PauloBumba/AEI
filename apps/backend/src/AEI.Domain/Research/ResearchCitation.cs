namespace AEI.Domain.Research;

/// <summary>
/// Citação de uma resposta — aponta SEMPRE para um registo real
/// (result|document|claim|publication|metric). Regra DOMAIN_MODEL.md §6:
/// a IA nunca cita "conhecimento" sem registo.
/// </summary>
public class ResearchCitation
{
    public int Id { get; private set; }
    public int AnswerId { get; private set; }
    public ResearchAnswer? Answer { get; private set; }
    public string TargetType { get; private set; } = "";
    public int TargetId { get; private set; }
    public string? Snippet { get; private set; }

    private ResearchCitation() { }

    public ResearchCitation(int answerId, string targetType, int targetId, string? snippet = null)
    {
        AnswerId = answerId;
        TargetType = targetType;
        TargetId = targetId;
        Snippet = snippet;
    }

    /// <summary>Constrói a citação pendurada na resposta — o EF resolve o FK no save.</summary>
    public ResearchCitation(ResearchAnswer answer, string targetType, int targetId, string? snippet = null)
        : this(answer.Id, targetType, targetId, snippet)
    {
        Answer = answer;
    }
}
