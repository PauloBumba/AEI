using AEI.Application.Common;
using AEI.Application.Identity;
using AEI.Infrastructure.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Bootstrap do admin inicial a partir de configuração
/// (<c>AEI:Admin:Email</c> / <c>AEI:Admin:Password</c>). Idempotente: só corre
/// quando as credenciais existem e não há nenhum utilizador na role Admin.
/// </summary>
public sealed class AdminBootstrapper(
    UserManager<AeiUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IOptions<BootstrapAdminOptions> options) : IAdminBootstrapper
{
    public async Task EnsureAdminAsync(CancellationToken cancellationToken = default)
    {
        var admin = options.Value;
        if (string.IsNullOrWhiteSpace(admin.Email) || string.IsNullOrWhiteSpace(admin.Password))
            return;

        if (await roleManager.RoleExistsAsync(AeiRoles.Admin)
            && (await userManager.GetUsersInRoleAsync(AeiRoles.Admin)).Count > 0)
            return;

        var email = admin.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AeiUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var created = await userManager.CreateAsync(user, admin.Password);
            if (!created.Succeeded)
                throw new InvalidOperationException(
                    $"Falha ao criar o admin inicial: {string.Join(", ", created.Errors.Select(e => e.Description))}");
        }
        else
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var reset = await userManager.ResetPasswordAsync(user, token, admin.Password);
            if (!reset.Succeeded)
                throw new InvalidOperationException(
                    $"Falha ao redefinir a password do admin inicial: {string.Join(", ", reset.Errors.Select(e => e.Description))}");
        }

        if (!await roleManager.RoleExistsAsync(AeiRoles.Admin))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(AeiRoles.Admin));
            if (!roleResult.Succeeded)
                throw new InvalidOperationException(
                    $"Falha ao criar a role Admin: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}");
        }

        if (!await userManager.IsInRoleAsync(user, AeiRoles.Admin))
        {
            var added = await userManager.AddToRoleAsync(user, AeiRoles.Admin);
            if (!added.Succeeded)
                throw new InvalidOperationException(
                    $"Falha ao atribuir a role Admin: {string.Join(", ", added.Errors.Select(e => e.Description))}");
        }
    }
}
