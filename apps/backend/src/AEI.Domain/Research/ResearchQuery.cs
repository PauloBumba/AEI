namespace AEI.Domain.Research;

/// <summary>Pergunta feita numa sessão do Research Desk.</summary>
public class ResearchQuery
{
    public int Id { get; private set; }
    public int SessionId { get; private set; }
    public ResearchSession? Session { get; private set; }
    public string Question { get; private set; } = "";
    public DateTime AskedAt { get; private set; }

    public ResearchAnswer? Answer { get; private set; }

    private ResearchQuery() { }

    public ResearchQuery(int sessionId, string question, DateTime askedAt)
    {
        SessionId = sessionId;
        Question = question;
        AskedAt = askedAt;
    }

    /// <summary>Constrói a pergunta pendurada na sessão — o EF resolve o FK no save.</summary>
    public ResearchQuery(ResearchSession session, string question, DateTime askedAt)
        : this(session.Id, question, askedAt)
    {
        Session = session;
    }
}
