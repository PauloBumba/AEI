using AEI.Application.Identity.Ports;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Directório de contas sobre o UserManager do Identity — usado pela
/// gestão admin (listar, suspender via lockout, reactivar). Suspensão
/// = LockoutEnd no futuro; reactivação limpa o lockout.
/// </summary>
public sealed class IdentityUserAccountDirectory(UserManager<AeiUser> userManager)
    : IUserAccountDirectory
{
    public async Task<IReadOnlyList<UserAccountSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        var users = await userManager.Users.ToListAsync(cancellationToken);
        var summaries = new List<UserAccountSummary>(users.Count);
        foreach (var user in users)
            summaries.Add(await ToSummaryAsync(user, cancellationToken));
        return summaries;
    }

    public async Task<UserAccountSummary?> FindAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null ? null : await ToSummaryAsync(user, cancellationToken);
    }

    public async Task SuspendAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException($"Utilizador {userId} não encontrado.");

        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
    }

    public async Task ReactivateAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException($"Utilizador {userId} não encontrado.");

        await userManager.SetLockoutEndDateAsync(user, null);
    }

    private async Task<UserAccountSummary> ToSummaryAsync(AeiUser user, CancellationToken cancellationToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new UserAccountSummary(
            user.Id,
            user.Email ?? user.UserName ?? "",
            user.DisplayName ?? "",
            roles.ToArray(),
            await userManager.IsLockedOutAsync(user));
    }
}
