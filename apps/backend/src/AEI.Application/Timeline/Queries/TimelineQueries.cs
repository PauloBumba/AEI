using AEI.Application.Timeline.Ports;
using AEI.BuildingBlocks.Application;
using MediatR;

namespace AEI.Application.Timeline.Queries;

// ===== DTOs =====

public sealed record ElectionCycleDto(int Id, string Name, int StartYear, int EndYear);

public sealed record ElectionRoundDto(
    int Id, int ElectionId, int? ElectionYear, string? ElectionType,
    int Number, DateTime? Date, string? SourceReference);

public sealed record ElectionTimelineEntryDto(
    int Id, int ElectionId, int? ElectionYear, DateTime Date,
    string Title, string? Description, string? SourceReference);

public sealed record EventEntityLinkDto(
    string EntityType, string EntityReference, string? Role);

public sealed record PoliticalEventDto(
    int Id, DateTime Date, string Title, string? Description,
    string? TerritoryCode, string? SourceReference,
    IReadOnlyList<EventEntityLinkDto> EntityLinks);

public sealed record PublicStatementDto(
    int Id, string? PersonName, string? PersonSlug,
    string? CandidacyName, string? SourceName,
    DateTime? Date, string Statement, string? SourceReference);

public sealed record ProposalClaimDto(
    int Id, string Claim, string SourceName,
    string VerificationStatus, string? SourceReference);

public sealed record ProposalDto(
    int Id, string Title, string? Content, string? SourceReference,
    int? ElectionYear, string? PartyAcronym, string? CandidacyName,
    IReadOnlyList<ProposalClaimDto> Claims);

// ===== Queries =====

/// <summary>Ciclos eleitorais conhecidos.</summary>
public sealed record GetElectionCyclesQuery
    : BaseQuery<IReadOnlyList<ElectionCycleDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["timeline"];
    public override TimeSpan? CacheDuration => TimeSpan.FromHours(1);
}

/// <summary>Rondas por eleição (ou todas), com a eleição resolvida.</summary>
public sealed record GetElectionRoundsQuery(int? ElectionId = null)
    : BaseQuery<IReadOnlyList<ElectionRoundDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["timeline"];
    public override TimeSpan? CacheDuration => TimeSpan.FromHours(1);
}

/// <summary>Marcos oficiais datados das eleições (mais recentes primeiro).</summary>
public sealed record GetElectionTimelineQuery(int? ElectionId = null, int Take = 100)
    : BaseQuery<IReadOnlyList<ElectionTimelineEntryDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["timeline"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(30);
}

/// <summary>
/// Eventos políticos datados, opcionalmente filtrados por entidade
/// ligada (entityType/entityReference) ou território. Com ligações.
/// </summary>
public sealed record GetPoliticalEventsQuery(
    string? EntityType = null, string? EntityReference = null,
    string? TerritoryCode = null, int Take = 50)
    : BaseQuery<IReadOnlyList<PoliticalEventDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["timeline"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(15);
}

/// <summary>Declarações públicas (discursos/entrevistas), por pessoa.</summary>
public sealed record GetPublicStatementsQuery(int? PersonId = null, int Take = 50)
    : BaseQuery<IReadOnlyList<PublicStatementDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["timeline"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(15);
}

/// <summary>Propostas/programas com as suas afirmações e fontes.</summary>
public sealed record GetProposalsQuery(
    int? ElectionId = null, int? PartyId = null, int Take = 50)
    : BaseQuery<IReadOnlyList<ProposalDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["timeline"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(15);
}

// ===== Handlers =====

public sealed class GetElectionCyclesQueryHandler(IElectionCalendarRepository repo)
    : IRequestHandler<GetElectionCyclesQuery, IReadOnlyList<ElectionCycleDto>>
{
    public async Task<IReadOnlyList<ElectionCycleDto>> Handle(
        GetElectionCyclesQuery request, CancellationToken cancellationToken)
    {
        var cycles = await repo.GetCyclesAsync(cancellationToken);
        return cycles.OrderBy(c => c.StartYear)
            .Select(c => new ElectionCycleDto(c.Id, c.Name, c.StartYear, c.EndYear))
            .ToList();
    }
}

public sealed class GetElectionRoundsQueryHandler(IElectionCalendarRepository repo)
    : IRequestHandler<GetElectionRoundsQuery, IReadOnlyList<ElectionRoundDto>>
{
    public async Task<IReadOnlyList<ElectionRoundDto>> Handle(
        GetElectionRoundsQuery request, CancellationToken cancellationToken)
    {
        var rounds = await repo.GetRoundsAsync(request.ElectionId, cancellationToken);
        return rounds.OrderBy(r => r.Election?.Year).ThenBy(r => r.Number)
            .Select(r => new ElectionRoundDto(
                r.Id, r.ElectionId, r.Election?.Year, r.Election?.Type,
                r.Number, r.Date, r.SourceReference)).ToList();
    }
}

public sealed class GetElectionTimelineQueryHandler(IElectionCalendarRepository repo)
    : IRequestHandler<GetElectionTimelineQuery, IReadOnlyList<ElectionTimelineEntryDto>>
{
    public async Task<IReadOnlyList<ElectionTimelineEntryDto>> Handle(
        GetElectionTimelineQuery request, CancellationToken cancellationToken)
    {
        var entries = await repo.GetTimelineEntriesAsync(
            request.ElectionId, Math.Clamp(request.Take, 1, 500), cancellationToken);
        return entries
            .OrderByDescending(e => e.Date)
            .Select(e => new ElectionTimelineEntryDto(
                e.Id, e.ElectionId, e.Election?.Year, e.Date, e.Title,
                e.Description, e.SourceReference))
            .ToList();
    }
}

public sealed class GetPoliticalEventsQueryHandler(IPoliticalEventRepository repo)
    : IRequestHandler<GetPoliticalEventsQuery, IReadOnlyList<PoliticalEventDto>>
{
    public async Task<IReadOnlyList<PoliticalEventDto>> Handle(
        GetPoliticalEventsQuery request, CancellationToken cancellationToken)
    {
        var events = await repo.GetEventsAsync(
            request.EntityType, request.EntityReference, request.TerritoryCode,
            Math.Clamp(request.Take, 1, 200), cancellationToken);

        return events.Select(e => new PoliticalEventDto(
            e.Id, e.Date, e.Title, e.Description, e.TerritoryCode,
            e.SourceReference,
            e.EntityLinks.Select(l => new EventEntityLinkDto(
                l.EntityType, l.EntityReference, l.Role)).ToList()))
            .ToList();
    }
}

public sealed class GetPublicStatementsQueryHandler(IPublicStatementRepository repo)
    : IRequestHandler<GetPublicStatementsQuery, IReadOnlyList<PublicStatementDto>>
{
    public async Task<IReadOnlyList<PublicStatementDto>> Handle(
        GetPublicStatementsQuery request, CancellationToken cancellationToken)
    {
        var statements = await repo.GetStatementsAsync(
            request.PersonId, Math.Clamp(request.Take, 1, 200), cancellationToken);

        return statements.Select(s => new PublicStatementDto(
            s.Id, s.Person?.FullName, s.Person?.Slug,
            s.Candidate?.BallotName ?? s.Candidate?.FullName,
            s.Source?.Name,
            s.Date, s.Statement, s.SourceReference)).ToList();
    }
}

public sealed class GetProposalsQueryHandler(IProposalRepository repo)
    : IRequestHandler<GetProposalsQuery, IReadOnlyList<ProposalDto>>
{
    public async Task<IReadOnlyList<ProposalDto>> Handle(
        GetProposalsQuery request, CancellationToken cancellationToken)
    {
        var proposals = await repo.GetProposalsAsync(
            request.ElectionId, request.PartyId,
            Math.Clamp(request.Take, 1, 200), cancellationToken);

        return proposals.Select(p => new ProposalDto(
            p.Id, p.Title, p.Content, p.SourceReference,
            p.Election?.Year, p.Party?.Acronym,
            p.Candidate?.BallotName ?? p.Candidate?.FullName,
            p.Claims.Select(c => new ProposalClaimDto(
                c.Id, c.SourceClaim?.Claim ?? "sem texto",
                c.SourceClaim?.Source?.Name ?? "desconhecida",
                c.SourceClaim?.VerificationStatus ?? "unverified",
                c.SourceClaim?.SourceReference)).ToList()))
            .ToList();
    }
}
