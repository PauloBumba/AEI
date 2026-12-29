using AEI.Application.Common.Interfaces;
using AEI.Domain.Governance;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Repositories;

/// <summary>
/// IAuditWriter sobre o AeiDbContext — a entrada fica pendente no
/// change tracker e commita junto com as alterações do comando pelo
/// TransactionBehavior (mesma transação, mesma unidade de trabalho).
/// </summary>
public sealed class AuditWriter(DbContext dbContext) : IAuditWriter
{
    public Task WriteAsync(AuditLog entry, CancellationToken cancellationToken = default)
    {
        dbContext.Set<AuditLog>().Add(entry);
        return Task.CompletedTask;
    }
}
