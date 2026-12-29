using AEI.Application.Common;
using AEI.Application.Electoral.Ports;
using AEI.Application.People.Ports;
using AEI.Application.Territorial.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.People;
using MediatR;

namespace AEI.Application.People.Commands;

/// <summary>
/// Regista pessoa pública no núcleo identitário (DOMAIN_MODEL.md §2 —
/// Person ≠ Candidacy ≠ cargo). Slug único quando fornecido; birthDate
/// não pode ser futura. Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterPersonCommand(
    string FullName, string? Slug = null, DateTime? BirthDate = null,
    string? Biography = null)
    : BaseCommand<Person>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "Person";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["people"];
}

public sealed class RegisterPersonCommandHandler(IPersonRepository people)
    : IRequestHandler<RegisterPersonCommand, Person>
{
    public async Task<Person> Handle(RegisterPersonCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ArgumentException("O nome completo é obrigatório.");

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? null : request.Slug.Trim().ToLowerInvariant();
        if (slug is not null && await people.ExistsBySlugAsync(slug, cancellationToken))
            throw new InvalidOperationException($"Já existe uma pessoa com o slug '{slug}'.");

        if (request.BirthDate is { } birth && birth.Date > DateTime.UtcNow.Date)
            throw new ArgumentException("A data de nascimento não pode ser futura.");

        var person = new Person(
            request.FullName.Trim(), slug, request.BirthDate, request.Biography);
        people.Add(person);
        return person;
    }
}

/// <summary>
/// Regista mandato — cargo público exercido com período. Pessoa e
/// eleição (se indicada) têm de existir; endedAt ≥ startedAt.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record AddMandateCommand(
    int PersonId, string Office, DateTime? StartedAt = null,
    DateTime? EndedAt = null, string? TerritoryCode = null, int? ElectionId = null)
    : BaseCommand<Mandate>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "Mandate";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["people"];
}

public sealed class AddMandateCommandHandler(
    IPersonRepository people,
    IElectionRepository elections,
    IGeographicUnitRepository units,
    IMandateRepository mandates)
    : IRequestHandler<AddMandateCommand, Mandate>
{
    public async Task<Mandate> Handle(AddMandateCommand request, CancellationToken cancellationToken)
    {
        if (!await people.ExistsAsync(request.PersonId, cancellationToken))
            throw new KeyNotFoundException($"Pessoa {request.PersonId} não encontrada.");
        if (string.IsNullOrWhiteSpace(request.Office))
            throw new ArgumentException("O cargo é obrigatório.");
        if (request.StartedAt is { } start && request.EndedAt is { } end && end < start)
            throw new ArgumentException("O fim do mandato não pode ser anterior ao início.");
        if (request.ElectionId is { } electionId && !await elections.ExistsAsync(electionId, cancellationToken))
            throw new KeyNotFoundException($"Eleição {electionId} não encontrada.");
        if (!string.IsNullOrWhiteSpace(request.TerritoryCode)
            && !await units.ExistsByCodeAsync(request.TerritoryCode.Trim(), cancellationToken))
            throw new KeyNotFoundException($"Unidade territorial '{request.TerritoryCode}' não encontrada.");

        var mandate = new Mandate(
            request.PersonId, request.Office.Trim().ToLowerInvariant(),
            request.StartedAt, request.EndedAt,
            request.TerritoryCode?.Trim(), request.ElectionId);
        mandates.Add(mandate);
        return mandate;
    }
}

/// <summary>
/// Regista vínculo temporal pessoa↔partido. Pessoa e partido têm de
/// existir; endedAt ≥ startedAt. Autorizado: Admin|Operator.
/// </summary>
public sealed record AddPartyMembershipCommand(
    int PersonId, int PartyId, DateTime? StartedAt = null,
    DateTime? EndedAt = null, string? Role = null)
    : BaseCommand<PartyMembership>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "PartyMembership";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["people"];
}

public sealed class AddPartyMembershipCommandHandler(
    IPersonRepository people,
    IPartyRepository parties,
    IPartyMembershipRepository memberships)
    : IRequestHandler<AddPartyMembershipCommand, PartyMembership>
{
    public async Task<PartyMembership> Handle(AddPartyMembershipCommand request, CancellationToken cancellationToken)
    {
        if (!await people.ExistsAsync(request.PersonId, cancellationToken))
            throw new KeyNotFoundException($"Pessoa {request.PersonId} não encontrada.");
        if (!await parties.ExistsAsync(request.PartyId, cancellationToken))
            throw new KeyNotFoundException($"Partido {request.PartyId} não encontrado.");
        if (request.StartedAt is { } start && request.EndedAt is { } end && end < start)
            throw new ArgumentException("O fim do vínculo não pode ser anterior ao início.");

        var membership = new PartyMembership(
            request.PersonId, request.PartyId,
            request.StartedAt, request.EndedAt, request.Role);
        memberships.Add(membership);
        return membership;
    }
}

/// <summary>
/// Regista candidatura formal — Person participando numa Election
/// (DOMAIN_MODEL.md §2). Status ∈ registered|approved|rejected|elected|
/// withdrawn; pessoa/eleição/partido/coligação validados. Autorizado:
/// Admin|Operator.
/// </summary>
public sealed record AddElectionCandidacyCommand(
    int PersonId, int ElectionId, string Status = "registered",
    int? PartyId = null, int? CoalitionId = null)
    : BaseCommand<ElectionCandidacy>, IAuthorizedRequest, IAuditableRequest
{
    internal static readonly string[] ValidStatuses =
        ["registered", "approved", "rejected", "elected", "withdrawn"];

    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "ElectionCandidacy";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["people"];
}

public sealed class AddElectionCandidacyCommandHandler(
    IPersonRepository people,
    IElectionRepository elections,
    IPartyRepository parties,
    ICoalitionRepository coalitions,
    IElectionCandidacyRepository candidacies)
    : IRequestHandler<AddElectionCandidacyCommand, ElectionCandidacy>
{
    public async Task<ElectionCandidacy> Handle(AddElectionCandidacyCommand request, CancellationToken cancellationToken)
    {
        if (!await people.ExistsAsync(request.PersonId, cancellationToken))
            throw new KeyNotFoundException($"Pessoa {request.PersonId} não encontrada.");
        if (!await elections.ExistsAsync(request.ElectionId, cancellationToken))
            throw new KeyNotFoundException($"Eleição {request.ElectionId} não encontrada.");

        var status = request.Status.Trim().ToLowerInvariant();
        if (!AddElectionCandidacyCommand.ValidStatuses.Contains(status))
            throw new ArgumentException(
                $"Estado inválido '{request.Status}'. Válidos: {string.Join(", ", AddElectionCandidacyCommand.ValidStatuses)}.");

        if (request.PartyId is { } partyId && !await parties.ExistsAsync(partyId, cancellationToken))
            throw new KeyNotFoundException($"Partido {partyId} não encontrado.");
        if (request.CoalitionId is { } coalitionId
            && await coalitions.FindByIdAsync(coalitionId, cancellationToken) is null)
            throw new KeyNotFoundException($"Coligação {coalitionId} não encontrada.");

        var candidacy = new ElectionCandidacy(
            request.PersonId, request.ElectionId, status, request.PartyId, request.CoalitionId);
        candidacies.Add(candidacy);
        return candidacy;
    }
}

/// <summary>
/// Adiciona secção biográfica com fonte (toda a afirmação tem
/// proveniência — DOMAIN_MODEL.md §4). Autorizado: Admin|Operator.
/// </summary>
public sealed record AddBiographySectionCommand(
    int PersonId, string Section, string Content, string? SourceReference = null)
    : BaseCommand<BiographySection>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "BiographySection";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["people"];
}

public sealed class AddBiographySectionCommandHandler(
    IPersonRepository people, IBiographySectionRepository sections)
    : IRequestHandler<AddBiographySectionCommand, BiographySection>
{
    public async Task<BiographySection> Handle(AddBiographySectionCommand request, CancellationToken cancellationToken)
    {
        if (!await people.ExistsAsync(request.PersonId, cancellationToken))
            throw new KeyNotFoundException($"Pessoa {request.PersonId} não encontrada.");
        if (string.IsNullOrWhiteSpace(request.Section) || string.IsNullOrWhiteSpace(request.Content))
            throw new ArgumentException("A secção e o conteúdo são obrigatórios.");

        var section = new BiographySection(
            request.PersonId, request.Section.Trim(), request.Content.Trim(), request.SourceReference);
        sections.Add(section);
        return section;
    }
}

/// <summary>
/// Adiciona posição política datada com fonte. Autorizado: Admin|Operator.
/// </summary>
public sealed record AddPoliticalPositionCommand(
    int PersonId, string Position, DateTime? DeclaredAt = null,
    string? Statement = null, string? SourceReference = null)
    : BaseCommand<PoliticalPosition>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "PoliticalPosition";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["people"];
}

public sealed class AddPoliticalPositionCommandHandler(
    IPersonRepository people, IPoliticalPositionRepository positions)
    : IRequestHandler<AddPoliticalPositionCommand, PoliticalPosition>
{
    public async Task<PoliticalPosition> Handle(AddPoliticalPositionCommand request, CancellationToken cancellationToken)
    {
        if (!await people.ExistsAsync(request.PersonId, cancellationToken))
            throw new KeyNotFoundException($"Pessoa {request.PersonId} não encontrada.");
        if (string.IsNullOrWhiteSpace(request.Position))
            throw new ArgumentException("A posição é obrigatória.");

        var position = new PoliticalPosition(
            request.PersonId, request.Position.Trim(),
            request.DeclaredAt, request.Statement, request.SourceReference);
        positions.Add(position);
        return position;
    }
}

/// <summary>
/// Regista acontecimento na história de um partido — EventType ∈
/// founded|fusion|split|rename|dissolved; fonte obrigatória
/// (DOMAIN_MODEL.md §2). Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterPartyHistoryCommand(
    int PartyId, string EventType, string Description,
    DateTime? Date = null, string? SourceReference = null)
    : BaseCommand<PartyHistory>, IAuthorizedRequest, IAuditableRequest
{
    internal static readonly string[] ValidEventTypes =
        ["founded", "fusion", "split", "rename", "dissolved"];

    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "PartyHistory";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["people"];
}

public sealed class RegisterPartyHistoryCommandHandler(
    IPartyRepository parties, IPartyHistoryRepository history)
    : IRequestHandler<RegisterPartyHistoryCommand, PartyHistory>
{
    public async Task<PartyHistory> Handle(RegisterPartyHistoryCommand request, CancellationToken cancellationToken)
    {
        if (!await parties.ExistsAsync(request.PartyId, cancellationToken))
            throw new KeyNotFoundException($"Partido {request.PartyId} não encontrado.");
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ArgumentException("A descrição é obrigatória.");
        if (string.IsNullOrWhiteSpace(request.SourceReference))
            throw new ArgumentException("A fonte é obrigatória para o histórico partidário.");

        var eventType = request.EventType.Trim().ToLowerInvariant();
        if (!RegisterPartyHistoryCommand.ValidEventTypes.Contains(eventType))
            throw new ArgumentException(
                $"Tipo de evento inválido '{request.EventType}'. Válidos: {string.Join(", ", RegisterPartyHistoryCommand.ValidEventTypes)}.");

        var entry = new PartyHistory(
            request.PartyId, eventType, request.Description.Trim(),
            request.Date, request.SourceReference.Trim());
        history.Add(entry);
        return entry;
    }
}

/// <summary>
/// Regista coligação eleitoral com os partidos membros (tudo na mesma
/// unidade de trabalho — membros entram via Members, o fixup EF atribui
/// a FK real no commit). Eleição e partidos validados; duplicados → 400.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterCoalitionCommand(
    string Name, int? ElectionId = null, IReadOnlyCollection<int>? PartyIds = null)
    : BaseCommand<Coalition>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "Coalition";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["people"];
}

public sealed class RegisterCoalitionCommandHandler(
    IElectionRepository elections,
    IPartyRepository parties,
    ICoalitionRepository coalitions)
    : IRequestHandler<RegisterCoalitionCommand, Coalition>
{
    public async Task<Coalition> Handle(RegisterCoalitionCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("O nome da coligação é obrigatório.");
        if (request.ElectionId is { } electionId && !await elections.ExistsAsync(electionId, cancellationToken))
            throw new KeyNotFoundException($"Eleição {electionId} não encontrada.");

        var partyIds = request.PartyIds?.Distinct().ToArray() ?? [];
        if (partyIds.Length != (request.PartyIds?.Count ?? 0))
            throw new ArgumentException("Há partidos duplicados na coligação.");
        foreach (var partyId in partyIds)
        {
            if (!await parties.ExistsAsync(partyId, cancellationToken))
                throw new KeyNotFoundException($"Partido {partyId} não encontrado.");
        }

        var coalition = new Coalition(request.Name.Trim(), request.ElectionId);
        foreach (var partyId in partyIds)
            coalition.Members.Add(new CoalitionMember(0, partyId));

        coalitions.Add(coalition);
        return coalition;
    }
}
