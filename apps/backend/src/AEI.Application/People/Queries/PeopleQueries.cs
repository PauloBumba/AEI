using AEI.Application.People.Ports;
using AEI.BuildingBlocks.Application;
using MediatR;

namespace AEI.Application.People.Queries;

// ===== DTOs =====

public sealed record PersonSummaryDto(
    int Id, string FullName, string? Slug, DateTime? BirthDate);

public sealed record BiographySectionDto(
    string Section, string Content, string? SourceReference);

public sealed record PoliticalPositionDto(
    string Position, string? Statement, DateTime? DeclaredAt,
    string? SourceReference);

public sealed record MandateDto(
    string Office, string? TerritoryCode, DateTime? StartedAt,
    DateTime? EndedAt, int? ElectionYear);

public sealed record PartyMembershipDto(
    string PartyName, string PartyAcronym, DateTime? StartedAt,
    DateTime? EndedAt, string? Role);

public sealed record ElectionCandidacyDto(
    int ElectionId, int? ElectionYear, string? ElectionType,
    string? PartyAcronym, int? CoalitionId, string Status);

/// <summary>
/// Perfil completo da pessoa — Person ≠ Candidacy ≠ cargo
/// (DOMAIN_MODEL.md §2). Cada secção carrega a sua fonte.
/// </summary>
public sealed record PersonDetailDto(
    int Id, string FullName, string? Slug, DateTime? BirthDate,
    string? Biography,
    IReadOnlyList<BiographySectionDto> BiographySections,
    IReadOnlyList<PoliticalPositionDto> Positions,
    IReadOnlyList<MandateDto> Mandates,
    IReadOnlyList<PartyMembershipDto> Memberships,
    IReadOnlyList<ElectionCandidacyDto> Candidacies);

public sealed record PartyHistoryDto(
    int Id, string EventType, string Description,
    DateTime? Date, string? SourceReference);

public sealed record CoalitionMemberDto(
    string PartyName, string PartyAcronym);

public sealed record CoalitionDto(
    int Id, string Name, int? ElectionYear,
    IReadOnlyList<CoalitionMemberDto> Members);

// ===== Queries =====

/// <summary>Pesquisa de pessoas por nome (parcial, case-insensitive).</summary>
public sealed record GetPeopleQuery(string? Term = null, int Take = 50)
    : BaseQuery<IReadOnlyList<PersonSummaryDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["people"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(30);
}

/// <summary>Pessoa por id ou slug com o agregado completo; null = 404.</summary>
public sealed record GetPersonQuery(int? Id = null, string? Slug = null)
    : BaseQuery<PersonDetailDto?>
{
    public override IReadOnlyCollection<string> CacheTags => ["people"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(15);
}

/// <summary>História de um partido — fundação, fusões, cisões...</summary>
public sealed record GetPartyHistoryQuery(int PartyId)
    : BaseQuery<IReadOnlyList<PartyHistoryDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["people"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(30);
}

/// <summary>Coligações (opcionalmente por eleição) com partidos membros.</summary>
public sealed record GetCoalitionsQuery(int? ElectionId = null)
    : BaseQuery<IReadOnlyList<CoalitionDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["people"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(30);
}

// ===== Handlers =====

public sealed class GetPeopleQueryHandler(IPersonRepository repo)
    : IRequestHandler<GetPeopleQuery, IReadOnlyList<PersonSummaryDto>>
{
    public async Task<IReadOnlyList<PersonSummaryDto>> Handle(
        GetPeopleQuery request, CancellationToken cancellationToken)
    {
        var people = await repo.SearchAsync(
            request.Term, Math.Clamp(request.Take, 1, 200), cancellationToken);
        return people.Select(p => new PersonSummaryDto(
            p.Id, p.FullName, p.Slug, p.BirthDate)).ToList();
    }
}

public sealed class GetPersonQueryHandler(IPersonRepository repo)
    : IRequestHandler<GetPersonQuery, PersonDetailDto?>
{
    public async Task<PersonDetailDto?> Handle(
        GetPersonQuery request, CancellationToken cancellationToken)
    {
        var p = await repo.GetAsync(request.Id, request.Slug, cancellationToken);
        if (p == null) return null;

        return new PersonDetailDto(
            p.Id, p.FullName, p.Slug, p.BirthDate, p.Biography,
            p.BiographySections.Select(s => new BiographySectionDto(
                s.Section, s.Content, s.SourceReference)).ToList(),
            p.Positions
                .OrderByDescending(x => x.DeclaredAt)
                .Select(x => new PoliticalPositionDto(
                    x.Position, x.Statement, x.DeclaredAt, x.SourceReference))
                .ToList(),
            p.Mandates
                .OrderByDescending(m => m.StartedAt)
                .Select(m => new MandateDto(
                    m.Office, m.TerritoryCode, m.StartedAt, m.EndedAt,
                    m.Election?.Year)).ToList(),
            p.Memberships
                .OrderByDescending(m => m.StartedAt)
                .Select(m => new PartyMembershipDto(
                    m.Party?.Name ?? "desconhecido",
                    m.Party?.Acronym ?? "?",
                    m.StartedAt, m.EndedAt, m.Role)).ToList(),
            p.Candidacies
                .Select(c => new ElectionCandidacyDto(
                    c.ElectionId, c.Election?.Year, c.Election?.Type,
                    c.Party?.Acronym, c.CoalitionId, c.Status)).ToList());
    }
}

public sealed class GetPartyHistoryQueryHandler(IPartyHistoryRepository repo)
    : IRequestHandler<GetPartyHistoryQuery, IReadOnlyList<PartyHistoryDto>>
{
    public async Task<IReadOnlyList<PartyHistoryDto>> Handle(
        GetPartyHistoryQuery request, CancellationToken cancellationToken)
    {
        var history = await repo.GetByPartyAsync(request.PartyId, cancellationToken);
        return history
            .OrderByDescending(h => h.Date)
            .Select(h => new PartyHistoryDto(
                h.Id, h.EventType, h.Description, h.Date, h.SourceReference))
            .ToList();
    }
}

public sealed class GetCoalitionsQueryHandler(ICoalitionRepository repo)
    : IRequestHandler<GetCoalitionsQuery, IReadOnlyList<CoalitionDto>>
{
    public async Task<IReadOnlyList<CoalitionDto>> Handle(
        GetCoalitionsQuery request, CancellationToken cancellationToken)
    {
        var coalitions = await repo.GetAllAsync(request.ElectionId, cancellationToken);
        return coalitions.Select(c => new CoalitionDto(
            c.Id, c.Name, c.Election?.Year,
            c.Members
                .OrderBy(m => m.Party?.Acronym)
                .Select(m => new CoalitionMemberDto(
                    m.Party?.Name ?? "desconhecido",
                    m.Party?.Acronym ?? "?"))
                .ToList())).ToList();
    }
}
