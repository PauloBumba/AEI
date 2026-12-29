using AEI.Application.Common;
using AEI.Application.Electoral.Ports;
using AEI.Application.Knowledge.Ports;
using AEI.Application.People.Ports;
using AEI.Application.Territorial.Ports;
using AEI.Application.Timeline.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Timeline;
using MediatR;

namespace AEI.Application.Timeline.Commands;

/// <summary>
/// Regista ciclo eleitoral (ex.: "Ciclo 2027") — agrupa Elections
/// (DOMAIN_MODEL.md §3). startYear ≤ endYear. Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterElectionCycleCommand(
    string Name, int StartYear, int EndYear)
    : BaseCommand<ElectionCycle>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "ElectionCycle";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["timeline"];
}

public sealed class RegisterElectionCycleCommandHandler(IElectionCalendarRepository calendar)
    : IRequestHandler<RegisterElectionCycleCommand, ElectionCycle>
{
    public async Task<ElectionCycle> Handle(RegisterElectionCycleCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("O nome do ciclo é obrigatório.");
        if (request.EndYear < request.StartYear)
            throw new ArgumentException("O ano final não pode ser anterior ao inicial.");

        var cycle = new ElectionCycle(request.Name.Trim(), request.StartYear, request.EndYear);
        calendar.Add(cycle);
        return cycle;
    }
}

/// <summary>
/// Regista ronda de uma eleição (1.ª volta, 2.ª volta...). Eleição tem
/// de existir; number ≥ 1. Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterElectionRoundCommand(
    int ElectionId, int Number, DateTime? Date = null, string? SourceReference = null)
    : BaseCommand<ElectionRound>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "ElectionRound";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["timeline"];
}

public sealed class RegisterElectionRoundCommandHandler(
    IElectionRepository elections, IElectionCalendarRepository calendar)
    : IRequestHandler<RegisterElectionRoundCommand, ElectionRound>
{
    public async Task<ElectionRound> Handle(RegisterElectionRoundCommand request, CancellationToken cancellationToken)
    {
        if (!await elections.ExistsAsync(request.ElectionId, cancellationToken))
            throw new KeyNotFoundException($"Eleição {request.ElectionId} não encontrada.");
        if (request.Number < 1)
            throw new ArgumentException("O número da ronda deve ser ≥ 1.");

        var round = new ElectionRound(request.ElectionId, request.Number, request.Date, request.SourceReference);
        calendar.Add(round);
        return round;
    }
}

/// <summary>
/// Regista marco oficial datado de uma eleição — convocação, propaganda,
/// apuramento (DOMAIN_MODEL.md §3). Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterElectionTimelineEntryCommand(
    int ElectionId, DateTime Date, string Title,
    string? Description = null, string? SourceReference = null)
    : BaseCommand<ElectionTimelineEntry>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "ElectionTimelineEntry";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["timeline"];
}

public sealed class RegisterElectionTimelineEntryCommandHandler(
    IElectionRepository elections, IElectionCalendarRepository calendar)
    : IRequestHandler<RegisterElectionTimelineEntryCommand, ElectionTimelineEntry>
{
    public async Task<ElectionTimelineEntry> Handle(RegisterElectionTimelineEntryCommand request, CancellationToken cancellationToken)
    {
        if (!await elections.ExistsAsync(request.ElectionId, cancellationToken))
            throw new KeyNotFoundException($"Eleição {request.ElectionId} não encontrada.");
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("O título do marco é obrigatório.");

        var entry = new ElectionTimelineEntry(
            request.ElectionId, request.Date, request.Title.Trim(), request.Description, request.SourceReference);
        calendar.Add(entry);
        return entry;
    }
}

/// <summary>
/// Liga um PoliticalEvent a uma entidade — sem FK polimórfica
/// (EntityType + EntityReference canónicos; Role: participant|speaker|
/// subject|...). Autorizado: Admin|Operator.
/// </summary>
public sealed record EventEntityLinkInput(string EntityType, string EntityReference, string? Role = null);

/// <summary>
/// Regista acontecimento político datado com fonte (DOMAIN_MODEL.md §4).
/// TerritoryCode validado contra o catálogo territorial quando indicado.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterPoliticalEventCommand(
    DateTime Date, string Title, string? Description = null,
    string? TerritoryCode = null, string? SourceReference = null,
    IReadOnlyCollection<EventEntityLinkInput>? Links = null)
    : BaseCommand<PoliticalEvent>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "PoliticalEvent";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["timeline"];
}

public sealed class RegisterPoliticalEventCommandHandler(
    IGeographicUnitRepository units, IPoliticalEventRepository events)
    : IRequestHandler<RegisterPoliticalEventCommand, PoliticalEvent>
{
    public async Task<PoliticalEvent> Handle(RegisterPoliticalEventCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("O título do acontecimento é obrigatório.");
        if (!string.IsNullOrWhiteSpace(request.TerritoryCode)
            && !await units.ExistsByCodeAsync(request.TerritoryCode.Trim(), cancellationToken))
            throw new KeyNotFoundException($"Unidade territorial '{request.TerritoryCode}' não encontrada.");

        var politicalEvent = new PoliticalEvent(
            request.Date, request.Title.Trim(), request.Description,
            request.TerritoryCode?.Trim(), request.SourceReference);

        foreach (var link in request.Links ?? [])
        {
            if (string.IsNullOrWhiteSpace(link.EntityType) || string.IsNullOrWhiteSpace(link.EntityReference))
                throw new ArgumentException("Cada ligação exige entityType e entityReference.");
            // EventId=0 pré-commit — o fixup EF atribui a FK real (mesmo
            // padrão de Document.Versions / Coalition.Members).
            politicalEvent.EntityLinks.Add(new EventEntityLink(0, link.EntityType.Trim(), link.EntityReference.Trim(), link.Role));
        }

        events.Add(politicalEvent);
        return politicalEvent;
    }
}

/// <summary>
/// Regista declaração pública — discurso, entrevista, debate — ligada a
/// pessoa/candidatura/fonte com proveniência (DOMAIN_MODEL.md §4).
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterPublicStatementCommand(
    string Statement, DateTime? Date = null, int? PersonId = null,
    int? CandidateId = null, int? SourceId = null, string? SourceReference = null)
    : BaseCommand<PublicStatement>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "PublicStatement";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["timeline"];
}

public sealed class RegisterPublicStatementCommandHandler(
    IPersonRepository people,
    ICandidacyRepository candidacies,
    IDataSourceRepository sources,
    IPublicStatementRepository statements)
    : IRequestHandler<RegisterPublicStatementCommand, PublicStatement>
{
    public async Task<PublicStatement> Handle(RegisterPublicStatementCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Statement))
            throw new ArgumentException("A declaração é obrigatória.");
        if (request.PersonId is { } personId && !await people.ExistsAsync(personId, cancellationToken))
            throw new KeyNotFoundException($"Pessoa {personId} não encontrada.");
        if (request.CandidateId is { } candidateId && !await candidacies.ExistsAsync(candidateId, cancellationToken))
            throw new KeyNotFoundException($"Candidatura {candidateId} não encontrada.");
        if (request.SourceId is { } sourceId
            && await sources.FindByIdAsync(sourceId, cancellationToken) is null)
            throw new KeyNotFoundException($"Fonte {sourceId} não encontrada.");

        var statement = new PublicStatement(
            request.Statement.Trim(), request.Date, request.PersonId,
            request.CandidateId, request.SourceId, request.SourceReference);
        statements.Add(statement);
        return statement;
    }
}

/// <summary>
/// Regista proposta/programa eleitoral ligado a candidatura, partido
/// ou eleição; as afirmações ligam-se via SourceClaimIds (proveniência
/// obrigatória — DOMAIN_MODEL.md §4/§8). Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterProposalCommand(
    string Title, int? CandidateId = null, int? PartyId = null,
    int? ElectionId = null, string? Content = null, string? SourceReference = null,
    IReadOnlyCollection<int>? SourceClaimIds = null)
    : BaseCommand<Proposal>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "Proposal";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["timeline"];
}

public sealed class RegisterProposalCommandHandler(
    ICandidacyRepository candidacies,
    IPartyRepository parties,
    IElectionRepository elections,
    ISourceClaimRepository claims,
    IProposalRepository proposals)
    : IRequestHandler<RegisterProposalCommand, Proposal>
{
    public async Task<Proposal> Handle(RegisterProposalCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("O título da proposta é obrigatório.");
        if (request.CandidateId is { } candidateId && !await candidacies.ExistsAsync(candidateId, cancellationToken))
            throw new KeyNotFoundException($"Candidatura {candidateId} não encontrada.");
        if (request.PartyId is { } partyId && !await parties.ExistsAsync(partyId, cancellationToken))
            throw new KeyNotFoundException($"Partido {partyId} não encontrado.");
        if (request.ElectionId is { } electionId && !await elections.ExistsAsync(electionId, cancellationToken))
            throw new KeyNotFoundException($"Eleição {electionId} não encontrada.");

        var claimIds = request.SourceClaimIds?.Distinct().ToArray() ?? [];
        foreach (var claimId in claimIds)
        {
            if (!await claims.ExistsAsync(claimId, cancellationToken))
                throw new KeyNotFoundException($"SourceClaim {claimId} não encontrado.");
        }

        var proposal = new Proposal(
            request.Title.Trim(), request.CandidateId, request.PartyId,
            request.ElectionId, request.Content, request.SourceReference);

        foreach (var claimId in claimIds)
            // ProposalId=0 pré-commit — fixup EF atribui a FK real.
            proposal.Claims.Add(new ProposalClaim(0, claimId));

        proposals.Add(proposal);
        return proposal;
    }
}
