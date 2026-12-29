using AEI.Application.Common;
using AEI.Application.Predictions.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Predictions;
using MediatR;

namespace AEI.Application.Predictions.Commands;

/// <summary>Resultado de sondagem para uma candidatura (percentagem 0–100).</summary>
public sealed record PollingResultInput(
    int? CandidacyId, decimal Percentage, decimal? MarginOfError = null);

/// <summary>
/// Regista uma sondagem pública com os seus resultados — âncora de
/// calibração do predict.run (DOMAIN_MODEL.md §9). Metodologia é
/// obrigatória: só entram sondagens com metodologia documentada.
/// Resultados entram via navegação (survey.Id é 0 pré-commit — fixup EF).
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterPollingSurveyCommand(
    string Pollster, DateTime FieldworkStart, DateTime FieldworkEnd,
    int SampleSize, string? Methodology = null, string? SourceReference = null,
    IReadOnlyList<PollingResultInput>? Results = null)
    : BaseCommand<PollingSurvey>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "PollingSurvey";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["polls", "predictions"];
}

public sealed class RegisterPollingSurveyCommandHandler(IPollingRepository polls)
    : IRequestHandler<RegisterPollingSurveyCommand, PollingSurvey>
{
    public async Task<PollingSurvey> Handle(
        RegisterPollingSurveyCommand request, CancellationToken cancellationToken)
    {
        var pollster = request.Pollster?.Trim() ?? "";
        if (pollster.Length == 0)
            throw new ArgumentException("Pollster é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Methodology))
            throw new ArgumentException(
                "Methodology é obrigatória — só entram sondagens com metodologia documentada.");
        if (request.FieldworkEnd < request.FieldworkStart)
            throw new ArgumentException("FieldworkEnd não pode ser anterior a FieldworkStart.");
        if (request.SampleSize <= 0)
            throw new ArgumentException("SampleSize tem de ser positivo.");

        var results = request.Results ?? [];
        foreach (var r in results)
        {
            if (r.Percentage < 0 || r.Percentage > 100)
                throw new ArgumentException(
                    $"Percentage {r.Percentage} fora do intervalo [0,100].");
            if (r.CandidacyId is { } cid
                && !await polls.CandidacyExistsAsync(cid, cancellationToken))
                throw new KeyNotFoundException($"Candidacy {cid} não encontrada.");
        }

        var survey = new PollingSurvey(pollster, request.FieldworkStart,
            request.FieldworkEnd, request.SampleSize,
            request.Methodology.Trim(), request.SourceReference?.Trim());
        foreach (var r in results)
            survey.Results.Add(new PollingResult(survey.Id, r.Percentage,
                r.CandidacyId, r.MarginOfError));

        polls.Add(survey);
        return survey;
    }
}
