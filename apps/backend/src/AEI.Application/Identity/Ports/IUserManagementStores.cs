using AEI.Domain.Governance;

namespace AEI.Application.Identity.Ports;

/// <summary>
/// Persistência dos convites de acesso (SECURITY_ARCHITECTURE §2) —
/// port do IInvitationRepository do InfraControl. O commit fica no
/// TransactionBehavior do pipeline CQRS.
/// </summary>
public interface IUserInviteRepository
{
    Task<UserInvite?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<UserInvite?> FindPendingByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserInvite>> ListAsync(CancellationToken cancellationToken = default);
    void Add(UserInvite invite);
}

/// <summary>Resumo de conta para o painel admin — nunca expõe password hash.</summary>
public sealed record UserAccountSummary(
    Guid Id, string Email, string DisplayName,
    IReadOnlyList<string> Roles, bool IsLockedOut);

/// <summary>
/// Directório de contas sobre o ASP.NET Core Identity — gestão admin
/// (listar, suspender, reactivar) e provisionamento do fluxo de convite.
/// </summary>
public interface IUserAccountDirectory
{
    Task<IReadOnlyList<UserAccountSummary>> ListAsync(CancellationToken cancellationToken = default);
    Task<UserAccountSummary?> FindAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SuspendAsync(Guid userId, CancellationToken cancellationToken = default);
    Task ReactivateAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Provisionamento de contas do fluxo de convite (port do
/// IInvitationAccountPort do InfraControl): o aceite cria a conta
/// INACTIVA (sem password — não consegue login); a activação define a
/// password e torna a conta utilizável.
/// </summary>
public interface IUserAccountProvisioner
{
    /// <summary>Cria utilizador sem password com as roles do convite. Erro se o e-mail já existir.</summary>
    Task<Guid> ProvisionInactiveAccountAsync(
        string email, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);

    /// <summary>Define a password da conta provisionada (única activação). Falha se já tiver password.</summary>
    Task<Identity.Authentication.OperationResult> SetPasswordAndActivateAsync(
        string email, string password, string? displayName = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Envio de e-mail transaccional de identidade (port do
/// IIdentityEmailSender do InfraControl). Adapter actual: logging —
/// o link de aceite fica no log até haver SMTP real.
/// </summary>
public interface IIdentityEmailSender
{
    Task SendInvitationAsync(string email, string acceptUrl, CancellationToken cancellationToken = default);
}
