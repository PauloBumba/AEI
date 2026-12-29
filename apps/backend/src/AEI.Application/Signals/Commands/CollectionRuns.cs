using AEI.Application.Common;
using AEI.Application.Signals.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Signals;
using MediatR;

namespace AEI.Application.Signals.Commands;

/// <summary>
/// Regista uma corrida do pipeline de recolha (operador ou coletor).
/// Status ∈ running|ok|failed|requires_credentials; plataforma e alvo
/// têm de existir e pertencer à mesma plataforma. Autorizado:
/// Admin|Operator.
/// </summary>
public sealed record RecordCollectionRunCommand(
    int PlatformId, string CollectorName, int? TargetId = null,
    DateTime? StartedAt = null, string? Status = null,
    DateTime? FinishedAt = null, int ItemsCollected = 0,
    int ItemsRejected = 0, string? Error = null, string? CorrelationId = null)
    : BaseCommand<CollectionRun>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "CollectionRun";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["pipeline-status"];
}

/// <summary>
/// Fecha uma corrida 'running' com resultado terminal
/// (ok|failed|requires_credentials) — transição única, 409 se já fechada.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record CompleteCollectionRunCommand(
    int Id, string Status, int ItemsCollected = 0, int ItemsRejected = 0,
    string? Error = null)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "CollectionRun";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["pipeline-status"];
}

public sealed class RecordCollectionRunCommandHandler(
    ICollectionRunRepository runs,
    ISocialPlatformRepository platforms,
    IMonitorTargetRepository targets)
    : IRequestHandler<RecordCollectionRunCommand, CollectionRun>
{
    internal static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase)
        { "running", "ok", "failed", "requires_credentials" };

    public async Task<CollectionRun> Handle(
        RecordCollectionRunCommand request, CancellationToken cancellationToken)
    {
        var collectorName = request.CollectorName?.Trim() ?? "";
        if (collectorName.Length == 0)
            throw new ArgumentException("CollectorName é obrigatório.");

        var status = request.Status?.Trim().ToLowerInvariant() ?? "running";
        if (!AllowedStatuses.Contains(status))
            throw new ArgumentException(
                $"Status inválido '{request.Status}'. Valores: {string.Join('|', AllowedStatuses.Order())}.");

        if (request.ItemsCollected < 0 || request.ItemsRejected < 0)
            throw new ArgumentException("Contadores não podem ser negativos.");

        var finishedAt = request.FinishedAt;
        if (finishedAt is { } f && f > DateTime.UtcNow)
            throw new ArgumentException("FinishedAt não pode estar no futuro.");

        var platform = (await platforms.GetAllAsync(cancellationToken))
            .FirstOrDefault(p => p.Id == request.PlatformId)
            ?? throw new KeyNotFoundException(
                $"Plataforma {request.PlatformId} não encontrada.");

        if (request.TargetId is { } targetId)
        {
            var target = await targets.FindByIdAsync(targetId, cancellationToken)
                ?? throw new KeyNotFoundException(
                    $"Alvo {targetId} não encontrado.");
            if (target.PlatformId != platform.Id)
                throw new ArgumentException(
                    $"Alvo {targetId} pertence à plataforma {target.PlatformId}, não a {platform.Id}.");
        }

        var run = new CollectionRun(platform.Id, collectorName,
            request.StartedAt ?? DateTime.UtcNow, request.TargetId,
            finishedAt, status, request.ItemsCollected, request.ItemsRejected,
            request.Error, request.CorrelationId);
        runs.Add(run);
        return run;
    }
}

public sealed class CompleteCollectionRunCommandHandler(
    ICollectionRunRepository runs)
    : IRequestHandler<CompleteCollectionRunCommand, bool>
{
    internal static readonly HashSet<string> TerminalStatuses =
        new(StringComparer.OrdinalIgnoreCase)
        { "ok", "failed", "requires_credentials" };

    public async Task<bool> Handle(
        CompleteCollectionRunCommand request, CancellationToken cancellationToken)
    {
        var status = request.Status?.Trim().ToLowerInvariant() ?? "";
        if (!TerminalStatuses.Contains(status))
            throw new ArgumentException(
                $"Status terminal inválido '{request.Status}'. Valores: {string.Join('|', TerminalStatuses.Order())}.");
        if (request.ItemsCollected < 0 || request.ItemsRejected < 0)
            throw new ArgumentException("Contadores não podem ser negativos.");

        var run = await runs.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Corrida {request.Id} não encontrada.");

        run.Complete(status, request.ItemsCollected, request.ItemsRejected,
            request.Error);
        return true;
    }
}
