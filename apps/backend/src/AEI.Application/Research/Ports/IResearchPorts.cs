using AEI.Domain.Research;

namespace AEI.Application.Research.Ports;

/// <summary>
/// Persistência do Research Desk — sessões, perguntas, respostas e
/// citações. O handler nunca chama SaveChanges directamente: flush
/// intermédio é exposto por SaveAsync quando IDs são precisos a meio do
/// fluxo (mesmo padrão do legado).
/// </summary>
public interface IResearchStore
{
    Task<ResearchSession?> GetSessionAsync(int sessionId, CancellationToken cancellationToken = default);

    void AddSession(ResearchSession session);
    void AddQuery(ResearchQuery query);
    void AddAnswer(ResearchAnswer answer);
    void AddCitation(ResearchCitation citation);

    /// <summary>Últimas N respostas da sessão (pergunta+resposta) — memória curta do RAG.</summary>
    Task<IReadOnlyList<(string Question, string Answer)>> GetRecentHistoryAsync(
        int sessionId, int take, CancellationToken cancellationToken = default);

    /// <summary>Respostas recentes com pergunta — base das "lacunas de conhecimento".</summary>
    Task<IReadOnlyList<ResearchAnswerSnapshot>> GetRecentAnswersAsync(
        int take, CancellationToken cancellationToken = default);

    Task<int> SaveAsync(CancellationToken cancellationToken = default);
}

public sealed record ResearchAnswerSnapshot(
    string Question, string Answer, DateTime AnsweredAt);

/// <summary>Citação produzida pelo engine — alvo é sempre um registo real.</summary>
public sealed record ResearchCitationDraft(string TargetType, int TargetId, string? Snippet);

/// <summary>Verificação pré-envio da resposta (official|verified|partial|unverified).</summary>
public sealed record ResearchVerification(string Status, string Corroboration, string Detail);

/// <summary>Resultado do pipeline RAG — texto, proveniência e evidência.</summary>
public sealed record ResearchEngineResult(
    string Answer,
    string ModelVersion,
    IReadOnlyList<ResearchCitationDraft> Citations,
    ResearchVerification Verification);

/// <summary>
/// Motor de resposta do Research Desk — intenção estruturada → RAG
/// interno (keyword + semântica) → síntese LLM com grounding →
/// verificação → aprendizagem. Implementado na Infrastructure sobre
/// AeiDbContext + IHttpClientFactory + IAiGateway.
/// </summary>
public interface IResearchAnswerEngine
{
    Task<ResearchEngineResult> AnswerAsync(
        string question,
        IReadOnlyList<(string Question, string Answer)> history,
        CancellationToken cancellationToken = default);
}

/// <summary>Fonte web externa rotulada — NUNCA verificada pelo AEI.</summary>
public sealed record WebSourceDto(string Title, string Snippet, string Url);

/// <summary>Pesquisa web avulsa — fora do fluxo do observatório (Opção A).</summary>
public interface IWebResearchService
{
    Task<IReadOnlyList<WebSourceDto>> SearchAsync(
        string question, CancellationToken cancellationToken = default);
}
