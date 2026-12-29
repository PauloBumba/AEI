using AEI.Application.Common;
using AEI.Application.Signals.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Signals;
using MediatR;

namespace AEI.Application.Signals.Commands;

/// <summary>
/// Regista um alvo de monitorização para os coletores sociais.
/// Kind ∈ page|channel|profile|term|keyword|event|theme; duplicado
/// (plataforma+kind+referência) → 409. Autorizado: Admin|Operator.
/// </summary>
public sealed record CreateMonitorTargetCommand(
    int PlatformId, string Kind, string Reference,
    string? DisplayName = null, int? CandidateId = null,
    int? PartyId = null, bool Active = true)
    : BaseCommand<MonitorTarget>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "MonitorTarget";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["monitor-targets"];
}

/// <summary>
/// Actualiza campos mutáveis do alvo (displayName, vínculos, active).
/// Kind/Reference são imutáveis — mudar a referência cria novo alvo.
/// </summary>
public sealed record UpdateMonitorTargetCommand(
    int Id, string? DisplayName = null,
    int? CandidateId = null, int? PartyId = null, bool Active = true)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "MonitorTarget";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["monitor-targets"];
}

public sealed class CreateMonitorTargetCommandHandler(
    IMonitorTargetRepository targets,
    ISocialPlatformRepository platforms)
    : IRequestHandler<CreateMonitorTargetCommand, MonitorTarget>
{
    internal static readonly HashSet<string> AllowedKinds =
        new(StringComparer.OrdinalIgnoreCase)
        { "page", "channel", "profile", "term", "keyword", "event", "theme" };

    // Devolve a entidade — o Id identity só é atribuído no commit do
    // TransactionBehavior, mas na mesma instância tracked (serializa certo).
    public async Task<MonitorTarget> Handle(
        CreateMonitorTargetCommand request, CancellationToken cancellationToken)
    {
        var kind = request.Kind?.Trim().ToLowerInvariant() ?? "";
        var reference = request.Reference?.Trim() ?? "";
        if (!AllowedKinds.Contains(kind))
            throw new ArgumentException(
                $"Kind inválido '{request.Kind}'. Valores: {string.Join('|', AllowedKinds.Order())}.");
        if (reference.Length == 0)
            throw new ArgumentException("Reference é obrigatória.");

        var platform = (await platforms.GetAllAsync(cancellationToken))
            .FirstOrDefault(p => p.Id == request.PlatformId)
            ?? throw new KeyNotFoundException(
                $"Plataforma {request.PlatformId} não encontrada.");

        if (await targets.ExistsAsync(
                platform.Id, kind, reference, cancellationToken))
            throw new InvalidOperationException(
                $"Já existe um alvo '{kind}:{reference}' nesta plataforma.");

        var target = new MonitorTarget(
            platform.Id, kind, reference, request.DisplayName?.Trim(),
            request.CandidateId, request.PartyId, request.Active);
        targets.Add(target);
        return target;
    }
}

public sealed class UpdateMonitorTargetCommandHandler(
    IMonitorTargetRepository targets)
    : IRequestHandler<UpdateMonitorTargetCommand, bool>
{
    public async Task<bool> Handle(
        UpdateMonitorTargetCommand request, CancellationToken cancellationToken)
    {
        var target = await targets.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"MonitorTarget {request.Id} não encontrado.");

        target.Update(request.DisplayName?.Trim(),
            request.CandidateId, request.PartyId, request.Active);
        return true;
    }
}
