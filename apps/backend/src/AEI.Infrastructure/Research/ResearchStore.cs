using AEI.Application.Research.Ports;
using AEI.Domain.Research;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Research;

/// <summary>
/// Persistência do Research Desk sobre AeiDbContext — sessão é lida
/// COM tracking (o handler pendura queries/respostas nela).
/// </summary>
public sealed class ResearchStore(AeiDbContext db) : IResearchStore
{
    public async Task<ResearchSession?> GetSessionAsync(
        int sessionId, CancellationToken cancellationToken = default)
        => await db.ResearchSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

    public void AddSession(ResearchSession session) => db.ResearchSessions.Add(session);
    public void AddQuery(ResearchQuery query) => db.ResearchQueries.Add(query);
    public void AddAnswer(ResearchAnswer answer) => db.ResearchAnswers.Add(answer);
    public void AddCitation(ResearchCitation citation) => db.ResearchCitations.Add(citation);

    public async Task<IReadOnlyList<(string Question, string Answer)>> GetRecentHistoryAsync(
        int sessionId, int take, CancellationToken cancellationToken = default)
        => await db.ResearchAnswers
            .AsNoTracking()
            .Where(a => a.Query != null && a.Query.SessionId == sessionId)
            .OrderByDescending(a => a.AnsweredAt)
            .Take(take)
            .Select(a => new ValueTuple<string, string>(a.Query!.Question, a.Answer))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ResearchAnswerSnapshot>> GetRecentAnswersAsync(
        int take, CancellationToken cancellationToken = default)
        => await db.ResearchAnswers
            .AsNoTracking()
            .OrderByDescending(a => a.AnsweredAt)
            .Take(take)
            .Select(a => new ResearchAnswerSnapshot(
                a.Query!.Question, a.Answer, a.AnsweredAt))
            .ToListAsync(cancellationToken);

    public Task<int> SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
