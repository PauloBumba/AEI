using AEI.Application.Identity.Ports;
using AEI.Domain.Governance;
using AEI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Auth;

/// <summary>Persistência dos convites sobre o AeiDbContext (mesma UoW dos comandos).</summary>
public sealed class UserInviteRepository(AeiDbContext dbContext) : IUserInviteRepository
{
    public Task<UserInvite?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.UserInvites
            .Include(i => i.RoleAssignments)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<UserInvite?> FindPendingByEmailAsync(string email, CancellationToken cancellationToken = default)
        => dbContext.UserInvites.FirstOrDefaultAsync(
            i => i.Email == email && i.Status == InviteStatus.Pending, cancellationToken);

    public async Task<IReadOnlyList<UserInvite>> ListAsync(CancellationToken cancellationToken = default)
        => await dbContext.UserInvites
            .Include(i => i.RoleAssignments)
            .OrderByDescending(i => i.CreateDateTime)
            .ToListAsync(cancellationToken);

    public void Add(UserInvite invite) => dbContext.UserInvites.Add(invite);
}
