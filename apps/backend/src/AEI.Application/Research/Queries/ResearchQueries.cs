using AEI.Application.Research.Ports;
using AEI.BuildingBlocks.Application;
using MediatR;

namespace AEI.Application.Research.Queries;

// ===== DTOs =====

public sealed record ResearchGapDto(string Question, DateTime LastAsked);

public sealed record ResearchGapsResult(IReadOnlyList<ResearchGapDto> Gaps, int Count);

public sealed record WebResearchResult(
    bool Verified, string Disclaimer, IReadOnlyList<WebSourceDto> Results);

// ===== Queries =====

/// <summary>
/// Lacunas de conhecimento — perguntas cuja última resposta foi
/// "sem informação". O job de retry re-tenta-as quando a base crescer.
/// </summary>
public sealed record GetResearchGapsQuery : BaseQuery<ResearchGapsResult>
{
    public override IReadOnlyCollection<string> CacheTags => ["research-gaps"];
}

/// <summary>
/// Pesquisa web AVULSA — fora do fluxo do observatório. Resultados são
/// fontes externas genéricas: NUNCA verificadas pelo AEI.
/// </summary>
public sealed record SearchWebQuery(string Question) : BaseQuery<WebResearchResult>;

// ===== Handlers =====

public sealed class GetResearchGapsQueryHandler(IResearchStore store)
    : IRequestHandler<GetResearchGapsQuery, ResearchGapsResult>
{
    public async Task<ResearchGapsResult> Handle(
        GetResearchGapsQuery request, CancellationToken cancellationToken)
    {
        var recent = await store.GetRecentAnswersAsync(300, cancellationToken);

        var gaps = recent
            .GroupBy(a => a.Question)
            .Select(g => g.First())
            .Where(a => a.Answer.StartsWith("Não encontrei") || a.Answer.Contains("LLM offline"))
            .OrderByDescending(a => a.AnsweredAt)
            .Take(20)
            .Select(a => new ResearchGapDto(a.Question, a.AnsweredAt))
            .ToList();

        return new ResearchGapsResult(gaps, gaps.Count);
    }
}

public sealed class SearchWebQueryHandler(IWebResearchService web)
    : IRequestHandler<SearchWebQuery, WebResearchResult>
{
    public async Task<WebResearchResult> Handle(
        SearchWebQuery request, CancellationToken cancellationToken)
    {
        var question = (request.Question ?? "").Trim();
        if (question.Length < 3)
            throw new ArgumentException("Pergunta demasiado curta.");
        if (question.Length > 300)
            throw new ArgumentException("Pergunta demasiado longa (máximo 300 caracteres).");

        var hits = await web.SearchAsync(question, cancellationToken);
        return new WebResearchResult(
            Verified: false,
            Disclaimer: "fontes web externas — informação geral, NÃO verificada editorialmente pelo AEI",
            Results: hits);
    }
}
