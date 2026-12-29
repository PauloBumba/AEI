using AEI.Application.Common;
using AEI.Application.Common.Interfaces;
using AEI.Application.Identity.Authentication;
using AEI.Domain.Events;
using AEI.Infrastructure.Auth;
using AEI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Implementação do fluxo de autenticação sobre o ASP.NET Core Identity.
/// Erros sobem em pt-BR no envelope ApiResponse via GlobalExceptionHandler
/// (KeyNotFoundException → 404, ArgumentException → 400).
/// </summary>
public sealed class IdentityAuthenticationService(
    UserManager<AeiUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    AeiDbContext dbContext,
    IDomainEventService domainEventService,
    ILogger<IdentityAuthenticationService> logger) : IIdentityAuthenticationService
{
    public async Task<OperationResult> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        if (await userManager.FindByEmailAsync(email) is not null)
            return OperationResult.Failure("Já existe um usuário com este e-mail.");

        var identityUser = new AeiUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = request.DisplayName.Trim()
        };

        var createResult = await userManager.CreateAsync(identityUser, request.Password);
        if (!createResult.Succeeded)
            return OperationResult.Failure(createResult.Errors.Select(error => error.Description).ToArray());

        await EnsureRoleAsync(AeiRoles.Viewer, cancellationToken);
        var roleResult = await userManager.AddToRoleAsync(identityUser, AeiRoles.Viewer);
        if (!roleResult.Succeeded)
            return OperationResult.Failure(roleResult.Errors.Select(error => error.Description).ToArray());

        // Evento de integração no Outbox — mesma garantia transaccional dos
        // aggregates (docs/06). Consumidores: auditoria, notificações.
        await domainEventService.PublishAsync(
            new UserRegisteredDomainEvent(identityUser.Id, email), cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("User {UserId} registered.", identityUser.Id);
        return OperationResult.Success();
    }

    public async Task<LoginOutcome> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        var identityUser = await userManager.FindByEmailAsync(email);
        if (identityUser is null || !await userManager.CheckPasswordAsync(identityUser, request.Password))
            return LoginOutcome.Failed(LoginFailure.InvalidCredentials);

        if (await userManager.IsLockedOutAsync(identityUser))
            return LoginOutcome.Failed(LoginFailure.AccountUnavailable);

        var roles = await userManager.GetRolesAsync(identityUser);
        var user = new AuthenticatedUser(
            identityUser.Id,
            identityUser.Email ?? email,
            identityUser.DisplayName ?? identityUser.UserName ?? email,
            roles.ToArray());

        return LoginOutcome.Success(new AuthenticationResult(user));
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private async Task EnsureRoleAsync(string role, CancellationToken cancellationToken)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Falha ao criar a role '{role}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }
    }
}
