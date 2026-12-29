using AEI.Application.Common;
using AEI.Application.Identity.Authentication;
using AEI.Application.Identity.Ports;
using AEI.Infrastructure.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Provisionamento de contas do fluxo de convite (port do
/// IInvitationAccountPort do InfraControl): o aceite cria o utilizador
/// SEM password — não consegue login; a activação define a password
/// (AddPasswordAsync — só funciona em conta ainda sem password).
/// </summary>
public sealed class IdentityUserAccountProvisioner(
    UserManager<AeiUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    ILogger<IdentityUserAccountProvisioner> logger)
    : IUserAccountProvisioner
{
    public async Task<Guid> ProvisionInactiveAccountAsync(
        string email, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(normalized) is not null)
            throw new InvalidOperationException(
                $"Já existe uma conta com o e-mail '{normalized}'.");

        var user = new AeiUser
        {
            Id = Guid.NewGuid(),
            UserName = normalized,
            Email = normalized,
            EmailConfirmed = true
        };

        var created = await userManager.CreateAsync(user);
        if (!created.Succeeded)
            throw new InvalidOperationException(
                $"Falha ao provisionar a conta: {string.Join(" ", created.Errors.Select(e => e.Description))}");

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));

            var added = await userManager.AddToRoleAsync(user, role);
            if (!added.Succeeded)
                throw new InvalidOperationException(
                    $"Falha ao atribuir a role '{role}': {string.Join(" ", added.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("Inactive account {UserId} provisioned for invite ({Email}).", user.Id, normalized);
        return user.Id;
    }

    public async Task<OperationResult> SetPasswordAndActivateAsync(
        string email, string password, string? displayName = null, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalized)
            ?? throw new KeyNotFoundException($"Conta '{normalized}' não encontrada.");

        if (user.PasswordHash is not null)
            return OperationResult.Failure("A conta já tem password definida.");

        var result = await userManager.AddPasswordAsync(user, password);
        if (!result.Succeeded)
            return OperationResult.Failure(result.Errors.Select(e => e.Description).ToArray());

        if (!string.IsNullOrWhiteSpace(displayName))
            user.DisplayName = displayName.Trim();

        return OperationResult.Success();
    }
}
