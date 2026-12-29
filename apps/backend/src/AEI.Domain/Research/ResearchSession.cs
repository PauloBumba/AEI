namespace AEI.Domain.Research;

/// <summary>
/// Sessão anónima do Research Desk — NÃO é conta de utilizador
/// (DOMAIN_MODEL.md §6/§10). Agrupa perguntas→respostas de uma conversa.
/// </summary>
public class ResearchSession
{
    public int Id { get; private set; }
    public string? AnonymousId { get; private set; }
    public DateTime StartedAt { get; private set; }

    public List<ResearchQuery> Queries { get; private set; } = [];

    private ResearchSession() { }

    public ResearchSession(string? anonymousId, DateTime startedAt)
    {
        AnonymousId = anonymousId;
        StartedAt = startedAt;
    }
}
