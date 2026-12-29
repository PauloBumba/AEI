using AEI.Application.Research.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Research;
using MediatR;

namespace AEI.Application.Research.Commands;

// ===== DTOs =====

public sealed record ResearchCitationDto(string Type, int Id, string? Snippet);

public sealed record ResearchVerificationDto(string Status, string Corroboration, string Detail);

public sealed record AskResearchResult(
    int SessionId,
    int AnswerId,
    string Answer,
    string? ModelVersion,
    IReadOnlyList<ResearchCitationDto> Citations,
    ResearchVerificationDto Verification);

/// <summary>
/// Pergunta ao Research Desk — anónima (sem login; AnonymousId só
/// correlaciona a conversa). Sessão existente = chat multi-turn;
/// SessionId null/inválido = nova sessão. Toda resposta cita registos
/// reais ou diz honestamente que não tem.
/// </summary>
public sealed record AskResearchQuestionCommand(
    string Question,
    string? AnonymousId = null,
    int? SessionId = null)
    : BaseCommand<AskResearchResult>;

public sealed class AskResearchQuestionCommandHandler(
    IResearchStore store,
    IResearchAnswerEngine engine)
    : IRequestHandler<AskResearchQuestionCommand, AskResearchResult>
{
    public async Task<AskResearchResult> Handle(
        AskResearchQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = (request.Question ?? "").Trim();
        if (question.Length < 3)
            throw new ArgumentException("Pergunta demasiado curta.");
        if (question.Length > 500)
            throw new ArgumentException("Pergunta demasiado longa (máximo 500 caracteres).");

        // Sessão existente (chat multi-turn) ou nova anónima.
        var session = request.SessionId is { } sid
            ? await store.GetSessionAsync(sid, cancellationToken)
            : null;
        var isNewSession = session is null;
        session ??= new ResearchSession(
            string.IsNullOrWhiteSpace(request.AnonymousId)
                ? Guid.NewGuid().ToString("N")[..16]
                : request.AnonymousId.Trim(),
            DateTime.UtcNow);
        if (isNewSession)
            store.AddSession(session);

        var query = new ResearchQuery(session, question, DateTime.UtcNow);
        store.AddQuery(query);
        await store.SaveAsync(cancellationToken); // flush — IDs para a resposta e o histórico

        // Memória curta: últimas 4 trocas — só para referências ("e ele?").
        var history = await store.GetRecentHistoryAsync(session.Id, 4, cancellationToken);

        var result = await engine.AnswerAsync(question, history, cancellationToken);

        var answer = new ResearchAnswer(query, result.Answer, DateTime.UtcNow,
            result.ModelVersion);
        store.AddAnswer(answer);
        foreach (var c in result.Citations)
            store.AddCitation(new ResearchCitation(answer, c.TargetType, c.TargetId, c.Snippet));
        await store.SaveAsync(cancellationToken);

        return new AskResearchResult(
            session.Id, answer.Id, answer.Answer, answer.ModelVersion,
            result.Citations
                .Select(c => new ResearchCitationDto(c.TargetType, c.TargetId, c.Snippet))
                .ToList(),
            new ResearchVerificationDto(
                result.Verification.Status, result.Verification.Corroboration,
                result.Verification.Detail));
    }
}
