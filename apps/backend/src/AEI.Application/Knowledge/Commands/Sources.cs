using AEI.Application.Common;
using AEI.Application.Knowledge.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Knowledge;
using MediatR;

namespace AEI.Application.Knowledge.Commands;

/// <summary>
/// Regista uma fonte no catálogo de proveniência. Kind ∈
/// official|news|social|document|survey; nome duplicado (CI) → 409.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record RegisterDataSourceCommand(
    string Name, string Kind, string? Url = null,
    string? ReliabilityNote = null, bool Active = true)
    : BaseCommand<DataSource>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "DataSource";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

/// <summary>Actualiza campos do catálogo de fontes — Admin|Operator.</summary>
public sealed record UpdateDataSourceCommand(
    int Id, string? Name = null, string? Kind = null, string? Url = null,
    string? ReliabilityNote = null, bool Active = true)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "DataSource";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

/// <summary>
/// Define/actualiza a política de acesso de uma fonte (upsert — uma
/// política por fonte). Policy ∈ public|requires_auth|restricted|
/// prohibited; "prohibited" = os coletores não devem tocar. ReviewedAt
/// marca a decisão. Autorizado: Admin|Operator.
/// </summary>
public sealed record SetSourceAccessPolicyCommand(
    int SourceId, string Policy, string? TermsNote = null)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "SourceAccessPolicy";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

/// <summary>
/// Regista uma execução de coleta de uma fonte (auditoria operacional
/// do pipeline documental). Status ∈ running|success|partial|failed.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record RecordSourceCollectionCommand(
    int SourceId, string? Status = null, int ItemsCollected = 0,
    DateTime? FinishedAt = null, string? Error = null)
    : BaseCommand<SourceCollection>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "SourceCollection";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

/// <summary>
/// Regista entrada manual no histórico de alterações da fonte.
/// ChangeType ∈ added|updated|removed|policy_change. Autorizado:
/// Admin|Operator.
/// </summary>
public sealed record RecordSourceHistoryCommand(
    int SourceId, string ChangeType, string? Notes = null)
    : BaseCommand<SourceUpdateHistory>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "SourceUpdateHistory";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["knowledge"];
}

public sealed class RegisterDataSourceCommandHandler(IDataSourceRepository sources)
    : IRequestHandler<RegisterDataSourceCommand, DataSource>
{
    internal static readonly HashSet<string> AllowedKinds =
        new(StringComparer.OrdinalIgnoreCase)
        { "official", "news", "social", "document", "survey" };

    public async Task<DataSource> Handle(
        RegisterDataSourceCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? "";
        var kind = request.Kind?.Trim().ToLowerInvariant() ?? "";
        if (name.Length == 0)
            throw new ArgumentException("Name é obrigatório.");
        if (!AllowedKinds.Contains(kind))
            throw new ArgumentException(
                $"Kind inválido '{request.Kind}'. Valores: {string.Join('|', AllowedKinds.Order())}.");
        if (await sources.ExistsByNameAsync(name, cancellationToken))
            throw new InvalidOperationException(
                $"Já existe uma fonte chamada '{name}'.");

        var source = new DataSource(name, kind, request.Url?.Trim(),
            request.ReliabilityNote?.Trim(), request.Active);
        sources.Add(source);
        // Via navegação: source.Id ainda é 0 — o fixup EF atribui a FK real.
        source.UpdateHistory.Add(new SourceUpdateHistory(
            source.Id, "added", DateTime.UtcNow,
            $"Fonte '{name}' registada no catálogo ({kind})."));
        return source;
    }
}

public sealed class UpdateDataSourceCommandHandler(
    IDataSourceRepository sources, ISourceUpdateHistoryRepository history)
    : IRequestHandler<UpdateDataSourceCommand, bool>
{
    public async Task<bool> Handle(
        UpdateDataSourceCommand request, CancellationToken cancellationToken)
    {
        var source = await sources.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Fonte {request.Id} não encontrada.");

        var kind = request.Kind?.Trim().ToLowerInvariant();
        if (kind is not null
            && !RegisterDataSourceCommandHandler.AllowedKinds.Contains(kind))
            throw new ArgumentException(
                $"Kind inválido '{request.Kind}'. Valores: official|news|social|document|survey.");

        source.Update(request.Name, kind, request.Url,
            request.ReliabilityNote, request.Active);
        history.Add(new SourceUpdateHistory(source.Id, "updated",
            DateTime.UtcNow, "Dados do catálogo actualizados."));
        return true;
    }
}

public sealed class SetSourceAccessPolicyCommandHandler(
    ISourceAccessPolicyRepository policies,
    IDataSourceRepository sources,
    ISourceUpdateHistoryRepository history)
    : IRequestHandler<SetSourceAccessPolicyCommand, bool>
{
    internal static readonly HashSet<string> AllowedPolicies =
        new(StringComparer.OrdinalIgnoreCase)
        { "public", "requires_auth", "restricted", "prohibited" };

    public async Task<bool> Handle(
        SetSourceAccessPolicyCommand request, CancellationToken cancellationToken)
    {
        var policy = request.Policy?.Trim().ToLowerInvariant() ?? "";
        if (!AllowedPolicies.Contains(policy))
            throw new ArgumentException(
                $"Política inválida '{request.Policy}'. Valores: {string.Join('|', AllowedPolicies.Order())}.");

        var source = await sources.FindByIdAsync(request.SourceId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Fonte {request.SourceId} não encontrada.");

        var existing = await policies.FindBySourceAsync(source.Id, cancellationToken);
        if (existing != null)
            existing.Update(policy, request.TermsNote);
        else
            policies.Add(new SourceAccessPolicy(
                source.Id, policy, DateTime.UtcNow, request.TermsNote));

        history.Add(new SourceUpdateHistory(source.Id, "policy_change",
            DateTime.UtcNow, $"Política de acesso definida como '{policy}'."));
        return true;
    }
}

public sealed class RecordSourceCollectionCommandHandler(
    ISourceCollectionRepository collections,
    IDataSourceRepository sources)
    : IRequestHandler<RecordSourceCollectionCommand, SourceCollection>
{
    internal static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase)
        { "running", "success", "partial", "failed" };

    public async Task<SourceCollection> Handle(
        RecordSourceCollectionCommand request, CancellationToken cancellationToken)
    {
        if (request.ItemsCollected < 0)
            throw new ArgumentException("ItemsCollected não pode ser negativo.");

        var status = request.Status?.Trim().ToLowerInvariant();
        if (status is { Length: > 0 }
            && !AllowedStatuses.Contains(status))
            throw new ArgumentException(
                $"Status inválido '{request.Status}'. Valores: {string.Join('|', AllowedStatuses.Order())}.");

        if (request.FinishedAt is { } finished && finished > DateTime.UtcNow)
            throw new ArgumentException("FinishedAt não pode estar no futuro.");

        var source = await sources.FindByIdAsync(request.SourceId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Fonte {request.SourceId} não encontrada.");

        var collection = new SourceCollection(source.Id, DateTime.UtcNow,
            request.FinishedAt, request.ItemsCollected,
            status is { Length: > 0 } ? status : null,
            string.IsNullOrWhiteSpace(request.Error) ? null : request.Error.Trim());
        collections.Add(collection);
        return collection;
    }
}

public sealed class RecordSourceHistoryCommandHandler(
    ISourceUpdateHistoryRepository history,
    IDataSourceRepository sources)
    : IRequestHandler<RecordSourceHistoryCommand, SourceUpdateHistory>
{
    internal static readonly HashSet<string> AllowedChangeTypes =
        new(StringComparer.OrdinalIgnoreCase)
        { "added", "updated", "removed", "policy_change" };

    public async Task<SourceUpdateHistory> Handle(
        RecordSourceHistoryCommand request, CancellationToken cancellationToken)
    {
        var changeType = request.ChangeType?.Trim().ToLowerInvariant() ?? "";
        if (!AllowedChangeTypes.Contains(changeType))
            throw new ArgumentException(
                $"ChangeType inválido '{request.ChangeType}'. Valores: {string.Join('|', AllowedChangeTypes.Order())}.");

        var source = await sources.FindByIdAsync(request.SourceId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"Fonte {request.SourceId} não encontrada.");

        var entry = new SourceUpdateHistory(source.Id, changeType,
            DateTime.UtcNow,
            string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim());
        history.Add(entry);
        return entry;
    }
}
