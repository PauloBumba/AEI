using AEI.Domain.Governance;

namespace AEI.Application.Common.Interfaces;

/// <summary>
/// Porta de escrita da trilha de auditoria (AuditBehavior → AuditLogs).
/// Só metadados: actor/action/entityType/at — nunca payloads do request
/// (podem conter dados pessoais ou segredos).
/// </summary>
public interface IAuditWriter
{
    Task WriteAsync(AuditLog entry, CancellationToken cancellationToken = default);
}
