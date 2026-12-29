using AEI.Application.Common;
using AEI.Application.Governance.Ports;
using AEI.BuildingBlocks.Application;
using MediatR;

namespace AEI.Application.Governance.Queries;

// ===== DTOs =====

public sealed record AuditLogDto(
    int Id, string Actor, string Action, string EntityType,
    int? EntityId, string? BeforeJson, string? AfterJson, DateTime At);

public sealed record PublicationStatusDto(
    int Id, string EntityType, int EntityId, string Status,
    string? ChangedBy, DateTime ChangedAt);

public sealed record RoleDto(
    int Id, string Name, string Description,
    IReadOnlyList<string> Permissions);

// ===== Queries =====

/// <summary>
/// Trilha de auditoria — contém snapshots Before/After, por isso
/// restrita a Admin|Operator (transparência ≠ exposição de dados
/// operacionais). Mais recentes primeiro.
/// </summary>
public sealed record GetAuditLogQuery(
    string? EntityType = null, int? EntityId = null,
    string? Action = null, int Take = 50)
    : BaseQuery<IReadOnlyList<AuditLogDto>>, IAuthorizedRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin, AeiRoles.Operator];
    public override IReadOnlyCollection<string> CacheTags => ["governance"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(1);
}

/// <summary>Estado de publicação dos registos — transparência pública.</summary>
public sealed record GetPublicationStatusesQuery(
    string? EntityType = null, string? Status = null, int Take = 100)
    : BaseQuery<IReadOnlyList<PublicationStatusDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["governance"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(5);
}

/// <summary>Papéis e permissões de domínio (RBAC legado, leitura).</summary>
public sealed record GetRolesQuery : BaseQuery<IReadOnlyList<RoleDto>>
{
    public override IReadOnlyCollection<string> CacheTags => ["governance"];
    public override TimeSpan? CacheDuration => TimeSpan.FromMinutes(30);
}

// ===== Handlers =====

public sealed class GetAuditLogQueryHandler(IAuditLogRepository repo)
    : IRequestHandler<GetAuditLogQuery, IReadOnlyList<AuditLogDto>>
{
    public async Task<IReadOnlyList<AuditLogDto>> Handle(
        GetAuditLogQuery request, CancellationToken cancellationToken)
    {
        var entries = await repo.GetEntriesAsync(
            request.EntityType, request.EntityId, request.Action,
            Math.Clamp(request.Take, 1, 200), cancellationToken);

        return entries.Select(e => new AuditLogDto(
            e.Id, e.Actor, e.Action, e.EntityType, e.EntityId,
            e.BeforeJson, e.AfterJson, e.At)).ToList();
    }
}

public sealed class GetPublicationStatusesQueryHandler(IPublicationStatusRepository repo)
    : IRequestHandler<GetPublicationStatusesQuery, IReadOnlyList<PublicationStatusDto>>
{
    public async Task<IReadOnlyList<PublicationStatusDto>> Handle(
        GetPublicationStatusesQuery request, CancellationToken cancellationToken)
    {
        var statuses = await repo.GetStatusesAsync(
            request.EntityType, request.Status,
            Math.Clamp(request.Take, 1, 500), cancellationToken);

        return statuses.Select(s => new PublicationStatusDto(
            s.Id, s.EntityType, s.EntityId, s.Status,
            s.ChangedBy, s.ChangedAt)).ToList();
    }
}

public sealed class GetRolesQueryHandler(IRoleRepository repo)
    : IRequestHandler<GetRolesQuery, IReadOnlyList<RoleDto>>
{
    public async Task<IReadOnlyList<RoleDto>> Handle(
        GetRolesQuery request, CancellationToken cancellationToken)
    {
        var roles = await repo.GetAllAsync(cancellationToken);
        return roles.Select(r => new RoleDto(
            r.Id, r.Name, r.Description,
            r.Permissions.Select(p => p.Name).OrderBy(n => n).ToList()))
            .ToList();
    }
}
