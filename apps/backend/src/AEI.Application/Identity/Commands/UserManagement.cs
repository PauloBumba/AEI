using System.Security.Cryptography;
using System.Text;
using AEI.Application.Common;
using AEI.Application.Identity.Ports;
using AEI.BuildingBlocks.Application;
using AEI.Domain.Governance;
using MediatR;

namespace AEI.Application.Identity.Commands;

// ---------- DTOs ----------

/// <summary>Token cru do convite — devolvido UMA vez na criação/rotação; a BD guarda só o hash.</summary>
public sealed record UserInviteCreatedDto(
    Guid Id, string Email, IReadOnlyList<string> Roles, string Token,
    DateTime ExpiresAt, string AcceptUrl);

public sealed record UserInviteDto(
    Guid Id, string Email, IReadOnlyList<string> Roles, string Status,
    DateTime ExpiresAt, DateTime CreatedAt, Guid CreatedBy, string? Notes);

/// <summary>Preview público do convite para a página de aceite — exige token válido.</summary>
public sealed record UserInvitePreviewDto(
    Guid Id, string Email, IReadOnlyList<string> Roles, string Status, DateTime ExpiresAt);

public sealed record UserAccountDto(
    Guid Id, string Email, string DisplayName,
    IReadOnlyList<string> Roles, bool IsLockedOut);

public sealed record AcceptUserInviteResult(Guid InvitationId, string Email, IReadOnlyList<string> Roles);
public sealed record ActivateUserInviteResult(Guid InvitationId, string Email);

// ---------- Comandos admin (role Admin) ----------

/// <summary>
/// Emite convite de acesso — só Admin (SECURITY_ARCHITECTURE §2).
/// Multi-role (Admin|Operator|Viewer); expiração em dias (1–30, default 7).
/// O e-mail com o link de aceite é enviado antes de persistir — falha de
/// envio não deixa convite pendente órfão (padrão InfraControl).
/// </summary>
public sealed record CreateUserInviteCommand(
    string Email, IReadOnlyCollection<string> Roles, int? ExpiresInDays = null,
    string? Notes = null, string? BaseUrl = null)
    : BaseCommand<UserInviteCreatedDto>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin];
    public string AuditResource => "UserInvite";
}

/// <summary>Actualiza as roles de um convite pendente (replace físico).</summary>
public sealed record SetUserInviteRolesCommand(Guid Id, IReadOnlyCollection<string> Roles)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin];
    public string AuditResource => "UserInvite";
}

/// <summary>Cancela um convite pendente — terminal.</summary>
public sealed record CancelUserInviteCommand(Guid Id)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin];
    public string AuditResource => "UserInvite";
}

/// <summary>
/// Reemite token de convite pendente (reenviar link) — o token anterior
/// morre; o novo é devolvido uma vez e enviado por e-mail.
/// </summary>
public sealed record RotateUserInviteTokenCommand(Guid Id, string? BaseUrl = null)
    : BaseCommand<UserInviteCreatedDto>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin];
    public string AuditResource => "UserInvite";
}

/// <summary>Lista convites (todos os estados) — só Admin.</summary>
public sealed record ListUserInvitesQuery
    : IQuery<IReadOnlyList<UserInviteDto>>, IAuthorizedRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin];
}

/// <summary>Lista contas admin — só Admin (gestão de utilizadores).</summary>
public sealed record ListUsersQuery
    : IQuery<IReadOnlyList<UserAccountDto>>, IAuthorizedRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin];
}

/// <summary>
/// Suspende conta (lockout do Identity). Não pode suspender-se a si
/// próprio nem o último admin activo — regra de segurança do painel.
/// </summary>
public sealed record SuspendUserCommand(Guid UserId)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin];
    public string AuditResource => "UserAccount";
}

/// <summary>Reverte suspensão — repõe acesso da conta.</summary>
public sealed record ReactivateUserCommand(Guid UserId)
    : BaseCommand<bool>, IAuthorizedRequest, IAuditableRequest
{
    public IReadOnlyCollection<string> RequiredRoles => [AeiRoles.Admin];
    public string AuditResource => "UserAccount";
}

// ---------- Fluxo público do convite (token = credencial) ----------

/// <summary>Preview do convite para a página de aceite — token validado.</summary>
public sealed record GetUserInviteQuery(Guid Id, string Token)
    : IQuery<UserInvitePreviewDto?>;

/// <summary>
/// Aceite do convite — marca Accepted e provisiona a conta INACTIVA
/// (sem password: não consegue login até à activação).
/// </summary>
public sealed record AcceptUserInviteCommand(Guid Id, string Token)
    : BaseCommand<AcceptUserInviteResult>;

/// <summary>Recusa do convite — terminal.</summary>
public sealed record RejectUserInviteCommand(Guid Id, string Token)
    : BaseCommand<bool>;

/// <summary>
/// Activação — única operação que torna a conta utilizável: define a
/// password da conta provisionada e marca o convite Activated.
/// </summary>
public sealed record ActivateUserInviteCommand(Guid Id, string Token, string Password, string? DisplayName = null)
    : BaseCommand<ActivateUserInviteResult>;

// ---------- Helpers ----------

/// <summary>Geração/hash de tokens de convite — token cru nunca é persistido.</summary>
public static class InviteTokens
{
    public static (string Token, string Hash) Generate()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return (token, Hash(token));
    }

    public static string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}

internal static class InviteRules
{
    internal static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    { AeiRoles.Admin, AeiRoles.Operator, AeiRoles.Viewer };

    /// <summary>Normaliza para a forma canónica das AeiRoles (Admin|Operator|Viewer).</summary>
    internal static string[] NormalizeRoles(IEnumerable<string> roles)
    {
        var normalized = roles
            .Select(role => role?.Trim() ?? "")
            .Where(role => role.Length > 0)
            .Select(role => AllowedRoles.FirstOrDefault(allowed =>
                string.Equals(allowed, role, StringComparison.OrdinalIgnoreCase)) ?? role)
            .ToArray();

        if (normalized.Length == 0)
            throw new ArgumentException("Ao menos uma função é obrigatória.");

        var invalid = normalized.FirstOrDefault(role => !AllowedRoles.Contains(role));
        if (invalid is not null)
            throw new ArgumentException(
                $"Role inválida '{invalid}'. Valores: {string.Join('|', AllowedRoles.Order())}.");

        return normalized.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static string DisplayStatus(UserInvite invite, DateTime utcNow)
        => invite.Status switch
        {
            InviteStatus.Pending when invite.ExpiresAt <= utcNow => "expired",
            _ => invite.Status.ToString().ToLowerInvariant()
        };

    internal static string BuildAcceptUrl(string? baseUrl, Guid inviteId, string token)
        => $"{(string.IsNullOrWhiteSpace(baseUrl) ? "http://localhost:5173" : baseUrl.TrimEnd('/'))}" +
           $"/invitations/{inviteId}?token={Uri.EscapeDataString(token)}";
}

// ---------- Handlers admin ----------

public sealed class CreateUserInviteCommandHandler(
    IUserInviteRepository invites,
    IIdentityEmailSender emailSender,
    ICurrentUserContext currentUser)
    : IRequestHandler<CreateUserInviteCommand, UserInviteCreatedDto>
{
    public async Task<UserInviteCreatedDto> Handle(
        CreateUserInviteCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? "";
        if (email.Length == 0 || !email.Contains('@'))
            throw new ArgumentException("Um e-mail válido é obrigatório.");

        var roles = InviteRules.NormalizeRoles(request.Roles ?? []);

        var days = Math.Clamp(request.ExpiresInDays ?? 7, 1, 30);

        if (currentUser.UserId is not { } createdBy || createdBy == Guid.Empty)
            throw new InvalidOperationException("O id do utilizador convidante é obrigatório.");

        if (await invites.FindPendingByEmailAsync(email, cancellationToken) is not null)
            throw new InvalidOperationException(
                $"Já existe um convite pendente para '{email}'. Cancele-o antes de criar outro.");

        var (token, hash) = InviteTokens.Generate();
        var invite = UserInvite.Create(
            email, hash, DateTime.UtcNow.AddDays(days), createdBy, roles, request.Notes);

        var acceptUrl = InviteRules.BuildAcceptUrl(request.BaseUrl, invite.Id, token);

        // E-mail antes de persistir (padrão InfraControl): falha de envio
        // não deixa convite pendente que bloqueie nova emissão.
        await emailSender.SendInvitationAsync(email, acceptUrl, cancellationToken);

        invites.Add(invite);

        return new UserInviteCreatedDto(
            invite.Id, invite.Email, invite.Roles.ToArray(), token, invite.ExpiresAt, acceptUrl);
    }
}

public sealed class SetUserInviteRolesCommandHandler(IUserInviteRepository invites)
    : IRequestHandler<SetUserInviteRolesCommand, bool>
{
    public async Task<bool> Handle(SetUserInviteRolesCommand request, CancellationToken cancellationToken)
    {
        var invite = await invites.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Convite {request.Id} não encontrado.");

        invite.SetRoles(InviteRules.NormalizeRoles(request.Roles ?? []));
        return true;
    }
}

public sealed class CancelUserInviteCommandHandler(IUserInviteRepository invites)
    : IRequestHandler<CancelUserInviteCommand, bool>
{
    public async Task<bool> Handle(CancelUserInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await invites.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Convite {request.Id} não encontrado.");

        invite.Cancel(DateTime.UtcNow);
        return true;
    }
}

public sealed class RotateUserInviteTokenCommandHandler(
    IUserInviteRepository invites, IIdentityEmailSender emailSender)
    : IRequestHandler<RotateUserInviteTokenCommand, UserInviteCreatedDto>
{
    public async Task<UserInviteCreatedDto> Handle(
        RotateUserInviteTokenCommand request, CancellationToken cancellationToken)
    {
        var invite = await invites.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Convite {request.Id} não encontrado.");

        var (token, hash) = InviteTokens.Generate();
        invite.RotateToken(hash, DateTime.UtcNow);

        var acceptUrl = InviteRules.BuildAcceptUrl(request.BaseUrl, invite.Id, token);
        await emailSender.SendInvitationAsync(invite.Email, acceptUrl, cancellationToken);

        return new UserInviteCreatedDto(
            invite.Id, invite.Email, invite.Roles.ToArray(), token, invite.ExpiresAt, acceptUrl);
    }
}

public sealed class ListUserInvitesQueryHandler(IUserInviteRepository invites)
    : IRequestHandler<ListUserInvitesQuery, IReadOnlyList<UserInviteDto>>
{
    public async Task<IReadOnlyList<UserInviteDto>> Handle(
        ListUserInvitesQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return (await invites.ListAsync(cancellationToken)).Select(invite => new UserInviteDto(
            invite.Id, invite.Email, invite.Roles.ToArray(),
            InviteRules.DisplayStatus(invite, now), invite.ExpiresAt, invite.CreateDateTime,
            invite.CreatedBy, invite.Notes)).ToArray();
    }
}

public sealed class ListUsersQueryHandler(IUserAccountDirectory directory)
    : IRequestHandler<ListUsersQuery, IReadOnlyList<UserAccountDto>>
{
    public async Task<IReadOnlyList<UserAccountDto>> Handle(
        ListUsersQuery request, CancellationToken cancellationToken)
        => (await directory.ListAsync(cancellationToken)).Select(user => new UserAccountDto(
            user.Id, user.Email, user.DisplayName, user.Roles, user.IsLockedOut)).ToArray();
}

public sealed class SuspendUserCommandHandler(
    IUserAccountDirectory directory,
    AEI.Application.Identity.Sessions.ISessionService sessions,
    ICurrentUserContext currentUser)
    : IRequestHandler<SuspendUserCommand, bool>
{
    public async Task<bool> Handle(SuspendUserCommand request, CancellationToken cancellationToken)
    {
        var target = await directory.FindAsync(request.UserId, cancellationToken)
            ?? throw new KeyNotFoundException($"Utilizador {request.UserId} não encontrado.");

        if (currentUser.UserId == target.Id)
            throw new InvalidOperationException("Não pode suspender a sua própria conta.");

        if (target.Roles.Contains(AeiRoles.Admin, StringComparer.OrdinalIgnoreCase))
        {
            var activeAdmins = (await directory.ListAsync(cancellationToken))
                .Where(user => user.Roles.Contains(AeiRoles.Admin, StringComparer.OrdinalIgnoreCase)
                    && !user.IsLockedOut && user.Id != target.Id)
                .ToArray();
            if (activeAdmins.Length == 0)
                throw new InvalidOperationException(
                    "Não pode suspender o último administrador activo.");
        }

        await directory.SuspendAsync(target.Id, cancellationToken);

        // Suspensão derruba as sessões vivas — sem isto o cookie do
        // utilizador suspenso continuava válido até ao ExpireTimeSpan.
        await sessions.RevokeAllAsync(target.Id, cancellationToken: cancellationToken);
        return true;
    }
}

public sealed class ReactivateUserCommandHandler(IUserAccountDirectory directory)
    : IRequestHandler<ReactivateUserCommand, bool>
{
    public async Task<bool> Handle(ReactivateUserCommand request, CancellationToken cancellationToken)
    {
        var target = await directory.FindAsync(request.UserId, cancellationToken)
            ?? throw new KeyNotFoundException($"Utilizador {request.UserId} não encontrado.");

        await directory.ReactivateAsync(target.Id, cancellationToken);
        return true;
    }
}

// ---------- Handlers do fluxo público ----------

public sealed class GetUserInviteQueryHandler(IUserInviteRepository invites)
    : IRequestHandler<GetUserInviteQuery, UserInvitePreviewDto?>
{
    public async Task<UserInvitePreviewDto?> Handle(
        GetUserInviteQuery request, CancellationToken cancellationToken)
    {
        var invite = await invites.FindByIdAsync(request.Id, cancellationToken);
        if (invite is null || !invite.TokenMatches(InviteTokens.Hash(request.Token ?? "")))
            return null;

        return new UserInvitePreviewDto(
            invite.Id, invite.Email, invite.Roles.ToArray(),
            InviteRules.DisplayStatus(invite, DateTime.UtcNow), invite.ExpiresAt);
    }
}

public sealed class AcceptUserInviteCommandHandler(
    IUserInviteRepository invites, IUserAccountProvisioner provisioner)
    : IRequestHandler<AcceptUserInviteCommand, AcceptUserInviteResult>
{
    public async Task<AcceptUserInviteResult> Handle(
        AcceptUserInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await invites.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Convite {request.Id} não encontrado.");

        invite.Accept(InviteTokens.Hash(request.Token ?? ""), DateTime.UtcNow);

        // O aceite provisiona a conta INACTIVA (sem password); ela só
        // fica utilizável no ActivateUserInviteCommand.
        var userId = await provisioner.ProvisionInactiveAccountAsync(
            invite.Email, invite.Roles, cancellationToken);
        invite.SetAcceptedUser(userId);

        return new AcceptUserInviteResult(invite.Id, invite.Email, invite.Roles.ToArray());
    }
}

public sealed class RejectUserInviteCommandHandler(IUserInviteRepository invites)
    : IRequestHandler<RejectUserInviteCommand, bool>
{
    public async Task<bool> Handle(RejectUserInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await invites.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Convite {request.Id} não encontrado.");

        invite.Reject(InviteTokens.Hash(request.Token ?? ""), DateTime.UtcNow);
        return true;
    }
}

public sealed class ActivateUserInviteCommandHandler(
    IUserInviteRepository invites, IUserAccountProvisioner provisioner)
    : IRequestHandler<ActivateUserInviteCommand, ActivateUserInviteResult>
{
    public async Task<ActivateUserInviteResult> Handle(
        ActivateUserInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await invites.FindByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Convite {request.Id} não encontrado.");

        var tokenHash = InviteTokens.Hash(request.Token ?? "");
        invite.EnsureActivatable(tokenHash, DateTime.UtcNow);

        var activation = await provisioner.SetPasswordAndActivateAsync(
            invite.Email, request.Password, request.DisplayName, cancellationToken);
        if (!activation.Succeeded)
            throw new ArgumentException(string.Join(" ", activation.Errors));

        invite.MarkActivated();
        return new ActivateUserInviteResult(invite.Id, invite.Email);
    }
}
