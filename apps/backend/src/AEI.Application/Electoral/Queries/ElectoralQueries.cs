using AEI.Application.Electoral.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Electoral;
using MediatR;

namespace AEI.Application.Electoral.Queries;

// ===== DTOs =====

public sealed record ProvinceDto(int Id, string Code, string Name, string? Capital, long? Population);

public sealed record ElectionDto(int Id, int Year, string Type,
    DateTime? FirstRoundDate, DateTime? SecondRoundDate, string? OfficialSource);

public sealed record ResultRowDto(
    int Id,
    int ElectionId,
    int? ProvinceId,
    string? ProvinceName,
    int? CandidacyId,
    string? CandidacyName,
    string? PartyAcronym,
    int? Round,
    long? Votes,
    decimal? Percentage,
    string? SourceReference,
    DateTime? PublishedAt);

// ===== Queries =====

/// <summary>Lista de províncias ordenada por nome — cacheável (dado de referência).</summary>
public sealed record GetProvincesQuery : BaseQuery<IReadOnlyList<ProvinceDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["provinces"];
}

/// <summary>Eleições registadas, mais recentes primeiro.</summary>
public sealed record GetElectionsQuery : BaseQuery<IReadOnlyList<ElectionDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["elections"];
}

/// <summary>
/// Resultados oficiais com joins Candidacy→PoliticalParty e Province.
/// electionId/provinceId null = todos / nacional.
/// </summary>
public sealed record GetElectionResultsQuery(int? ElectionId = null, int? ProvinceId = null)
    : BaseQuery<IReadOnlyList<ResultRowDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["official-results"];
}

// ===== Handlers =====

public sealed class GetProvincesQueryHandler(IProvinceRepository repository)
    : IRequestHandler<GetProvincesQuery, IReadOnlyList<ProvinceDto>>
{
    public async Task<IReadOnlyList<ProvinceDto>> Handle(
        GetProvincesQuery request, CancellationToken cancellationToken)
        => (await repository.GetAllAsync(cancellationToken))
            .OrderBy(p => p.Name)
            .Select(p => new ProvinceDto(p.Id, p.Code, p.Name, p.Capital, p.Population))
            .ToList();
}

public sealed class GetElectionsQueryHandler(IElectionRepository repository)
    : IRequestHandler<GetElectionsQuery, IReadOnlyList<ElectionDto>>
{
    public async Task<IReadOnlyList<ElectionDto>> Handle(
        GetElectionsQuery request, CancellationToken cancellationToken)
        => (await repository.GetAllAsync(cancellationToken))
            .OrderByDescending(e => e.Year)
            .Select(e => new ElectionDto(e.Id, e.Year, e.Type,
                e.FirstRoundDate, e.SecondRoundDate, e.OfficialSource))
            .ToList();
}

public sealed class GetElectionResultsQueryHandler(IElectoralResultRepository repository)
    : IRequestHandler<GetElectionResultsQuery, IReadOnlyList<ResultRowDto>>
{
    public async Task<IReadOnlyList<ResultRowDto>> Handle(
        GetElectionResultsQuery request, CancellationToken cancellationToken)
        => (await repository.GetResultsAsync(request.ElectionId, request.ProvinceId, cancellationToken))
            .OrderByDescending(r => r.Percentage ?? 0)
            .Select(Map)
            .ToList();

    private static ResultRowDto Map(ElectoralResult r) => new(
        r.Id, r.ElectionId, r.ProvinceId, r.Province?.Name,
        r.CandidacyId, r.Candidacy?.BallotName ?? r.Candidacy?.FullName,
        r.Candidacy?.Party?.Acronym,
        r.Round, r.Votes, r.Percentage, r.SourceReference, r.PublishedAt);
}
