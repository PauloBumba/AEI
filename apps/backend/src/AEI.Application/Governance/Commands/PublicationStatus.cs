using AEI.Application.Common;
using AEI.Application.Common.Interfaces;
using AEI.Application.Governance.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Governance;
using MediatR;

namespace AEI.Application.Governance.Commands;

/// <summary>
/// Muda o estado de publicação de um registo — máquina de estados
/// draft→review→published|archived (DOMAIN_MODEL.md §7). Cada mudança
/// é um NOVO registo datado com o autor (histórico append-only,
/// nunca UPDATE). ChangedBy vem do contexto autenticado.
/// Autorizado: Admin|Operator.
/// </summary>
public sealed record ChangePublicationStatusCommand(
    string EntityType, int EntityId, string Status)
    : BaseCommand<PublicationStatusRecord>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public string AuditResource => "PublicationStatusRecord";
    public override IReadOnlyCollection<string> CacheKeysToInvalidate => ["governance"];
}

public sealed class ChangePublicationStatusCommandHandler(
    IPublicationStatusRepository statuses,
    ICurrentUserContext currentUser)
    : IRequestHandler<ChangePublicationStatusCommand, PublicationStatusRecord>
{
    internal static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase)
        { "draft", "review", "published", "archived" };

    /// <summary>Transições legais a partir de cada estado actual.</summary>
    private static readonly Dictionary<string, HashSet<string>> Transitions = new()
    {
        ["draft"] = new(StringComparer.OrdinalIgnoreCase) { "review", "archived" },
        ["review"] = new(StringComparer.OrdinalIgnoreCase) { "published", "draft", "archived" },
        ["published"] = new(StringComparer.OrdinalIgnoreCase) { "archived", "draft" },
        ["archived"] = new(StringComparer.OrdinalIgnoreCase) { "review" },
    };

    public async Task<PublicationStatusRecord> Handle(
        ChangePublicationStatusCommand request, CancellationToken cancellationToken)
    {
        var entityType = request.EntityType?.Trim() ?? "";
        if (entityType.Length == 0)
            throw new ArgumentException("EntityType é obrigatório.");
        if (request.EntityId <= 0)
            throw new ArgumentException("EntityId tem de ser positivo.");

        var status = request.Status?.Trim().ToLowerInvariant() ?? "";
        if (!AllowedStatuses.Contains(status))
            throw new ArgumentException(
                $"Status inválido '{request.Status}'. Valores: {string.Join('|', AllowedStatuses.Order())}.");

        var current = await statuses.GetLatestStatusAsync(
            entityType, request.EntityId, cancellationToken);
        var from = current?.Status ?? "draft"; // sem registo = rascunho implícito

        if (!Transitions.TryGetValue(from, out var allowed))
            throw new InvalidOperationException(
                $"Estado actual '{from}' não tem transições definidas.");
        if (!allowed!.Contains(status))
            throw new InvalidOperationException(
                $"Transição '{from}' → '{status}' não é permitida " +
                "(nada é publicado sem passar por revisão). " +
                $"Permitidas: {string.Join('|', allowed.Order())}.");

        var actor = currentUser.UserName
            ?? currentUser.UserId?.ToString()
            ?? "unknown";
        var record = new PublicationStatusRecord(
            entityType, request.EntityId, status, DateTime.UtcNow, actor);
        statuses.Add(record);
        return record;
    }
}
