using AEI.Domain.Governance;

namespace AEI.Application.Governance.Ports;

public interface IAuditLogRepository
{
    Task<IReadOnlyList<AuditLog>> GetEntriesAsync(
        string? entityType = null,
        int? entityId = null,
        string? action = null,
        int take = 50,
        CancellationToken cancellationToken = default);
}

public interface IPublicationStatusRepository
{
    Task<IReadOnlyList<PublicationStatusRecord>> GetStatusesAsync(
        string? entityType = null,
        string? status = null,
        int take = 100,
        CancellationToken cancellationToken = default);

    /// <summary>Estado actual (registo mais recente) de uma entidade.</summary>
    Task<PublicationStatusRecord?> GetLatestStatusAsync(
        string entityType, int entityId, CancellationToken cancellationToken = default);

    void Add(PublicationStatusRecord record);
}

public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default);
}
