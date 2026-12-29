using AEI.Application.Predictions.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Predictions;
using MediatR;

namespace AEI.Application.Predictions.Queries;

// ===== DTOs =====

public sealed record PredictionEstimateDto(
    int Id, string? CandidacyName, string? PartyAcronym,
    string? ProvinceCode, decimal? PointEstimate,
    decimal? LowerBound, decimal? UpperBound, string? UncertaintyNote);

public sealed record PredictionScenarioDto(
    string Name, string? Assumptions, decimal? Probability);

/// <summary>
/// Última previsão — SEMPRE com intervalo de incerteza e disclaimer;
/// nunca se apresenta como resultado oficial (DOMAIN_MODEL.md §9).
/// </summary>
public sealed record LatestPredictionResult(
    int RunId, DateTime RunAt,
    string ModelName, string ModelVersion, string Methodology, bool ModelActive,
    int? ElectionYear,
    IReadOnlyList<PredictionEstimateDto> Estimates,
    IReadOnlyList<PredictionScenarioDto> Scenarios,
    string Disclaimer);

public sealed record PredictionRunDto(
    int Id, DateTime RunAt, int? ElectionYear,
    string ModelName, string ModelVersion, int EstimatesCount);

public sealed record PollingResultDto(
    string? CandidacyName, decimal Percentage, decimal? MarginOfError);

public sealed record PollingSurveyDto(
    int Id, string Pollster, DateTime FieldworkStart, DateTime FieldworkEnd,
    int SampleSize, string? Methodology, string? SourceReference,
    IReadOnlyList<PollingResultDto> Results);

public sealed record BacktestResultDto(
    string Metric, double? Value, string? Details,
    int? ElectionYear, string ModelName);

// ===== Queries =====

/// <summary>Última corrida de previsão com estimativas e cenários.</summary>
public sealed record GetLatestPredictionQuery : BaseQuery<LatestPredictionResult?>
{
    public override IReadOnlyCollection<string> CacheTags => ["predictions"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(5);
}

/// <summary>Histórico de corridas de previsão (mais recentes primeiro).</summary>
public sealed record GetPredictionRunsQuery(int Take = 10) : BaseQuery<IReadOnlyList<PredictionRunDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["predictions"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(5);
}

/// <summary>Sondagens públicas por ordem de trabalho de campo.</summary>
public sealed record GetPollingSurveysQuery(int Take = 20) : BaseQuery<IReadOnlyList<PollingSurveyDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["polls"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(15);
}

/// <summary>Backtests dos modelos — evidência de calibração.</summary>
public sealed record GetBacktestResultsQuery : BaseQuery<IReadOnlyList<BacktestResultDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["predictions"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(30);
}

// ===== Handlers =====

public sealed class GetLatestPredictionQueryHandler(IPredictionRepository repo)
    : IRequestHandler<GetLatestPredictionQuery, LatestPredictionResult?>
{
    private const string Disclaimer =
        "estimativas com incerteza — não são resultados oficiais nem sondagens";

    public async Task<LatestPredictionResult?> Handle(
        GetLatestPredictionQuery request, CancellationToken cancellationToken)
    {
        var run = await repo.GetLatestRunAsync(cancellationToken);
        if (run == null) return null; // honesto: ainda não há previsão

        var scenarios = await repo.GetScenariosAsync(run.Id, cancellationToken);

        return new LatestPredictionResult(
            run.Id, run.RunAt,
            run.Model?.Name ?? "desconhecido",
            run.Model?.Version ?? "?",
            run.Model?.Methodology ?? "",
            run.Model?.IsActive ?? false,
            run.Election?.Year,
            run.Estimates
                .OrderByDescending(e => e.PointEstimate)
                .Select(e => new PredictionEstimateDto(
                    e.Id, e.Candidacy?.FullName, e.Candidacy?.Party?.Acronym,
                    e.ProvinceCode, e.PointEstimate, e.LowerBound, e.UpperBound,
                    e.UncertaintyNote))
                .ToList(),
            scenarios
                .OrderByDescending(s => s.Probability)
                .Select(s => new PredictionScenarioDto(s.Name, s.Assumptions, s.Probability))
                .ToList(),
            Disclaimer);
    }
}

public sealed class GetPredictionRunsQueryHandler(IPredictionRepository repo)
    : IRequestHandler<GetPredictionRunsQuery, IReadOnlyList<PredictionRunDto>>
{
    public async Task<IReadOnlyList<PredictionRunDto>> Handle(
        GetPredictionRunsQuery request, CancellationToken cancellationToken)
    {
        var runs = await repo.GetRecentRunsAsync(
            Math.Clamp(request.Take, 1, 50), cancellationToken);
        return runs.Select(r => new PredictionRunDto(
            r.Id, r.RunAt, r.Election?.Year,
            r.Model?.Name ?? "desconhecido", r.Model?.Version ?? "?",
            r.Estimates.Count)).ToList();
    }
}

public sealed class GetPollingSurveysQueryHandler(IPollingRepository repo)
    : IRequestHandler<GetPollingSurveysQuery, IReadOnlyList<PollingSurveyDto>>
{
    public async Task<IReadOnlyList<PollingSurveyDto>> Handle(
        GetPollingSurveysQuery request, CancellationToken cancellationToken)
    {
        var surveys = await repo.GetSurveysAsync(
            Math.Clamp(request.Take, 1, 100), cancellationToken);
        return surveys.Select(s => new PollingSurveyDto(
            s.Id, s.Pollster, s.FieldworkStart, s.FieldworkEnd, s.SampleSize,
            s.Methodology, s.SourceReference,
            s.Results
                .OrderByDescending(r => r.Percentage)
                .Select(r => new PollingResultDto(
                    r.Candidacy?.FullName, r.Percentage, r.MarginOfError))
                .ToList()))
            .ToList();
    }
}

public sealed class GetBacktestResultsQueryHandler(IPredictionRepository repo)
    : IRequestHandler<GetBacktestResultsQuery, IReadOnlyList<BacktestResultDto>>
{
    public async Task<IReadOnlyList<BacktestResultDto>> Handle(
        GetBacktestResultsQuery request, CancellationToken cancellationToken)
    {
        var results = await repo.GetBacktestsAsync(cancellationToken);
        return results.Select(b => new BacktestResultDto(
            b.Metric, b.Value, b.Details, b.Election?.Year,
            b.Model?.Name ?? "desconhecido")).ToList();
    }
}
