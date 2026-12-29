using System.Security.Cryptography;
using System.Text;
using AEI.Domain.Common;
using AEI.Domain.Common.Entities;

namespace AEI.Domain.Governance;

/// <summary>
/// Convite de acesso à administração — port do <c>Invitation</c> do
/// InfraControl (SECURITY_ARCHITECTURE §2, ADMIN_PANEL_SPEC §4.5).
/// Token único: a BD guarda só o hash; o token cru trafega no link/e-mail.
/// Fluxo: Pending →(aceite com token)→ Accepted →(password definida)→
/// Activated — a conta é provisionada inactiva no aceite e só fica
/// utilizável na activação. Rejected/Expired/Cancelled são terminais.
/// </summary>
public sealed class UserInvite : Entity
{
    private readonly List<UserInviteRole> _roles = [];

    /// <summary>E-mail convidado — a conta provisionada usa exactamente este e-mail.</summary>
    public string Email { get; private set; } = "";

    /// <summary>SHA-256 hex do token — o token cru só existe no link/e-mail.</summary>
    public string TokenHash { get; private set; } = "";

    public InviteStatus Status { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public Guid? AcceptedUserId { get; private set; }
    public string? Notes { get; private set; }

    /// <summary>Roles do convite (Admin|Operator|Viewer) — atribuídas à conta no aceite.</summary>
    public IReadOnlyCollection<string> Roles => _roles.Select(role => role.Role).ToArray();

    // A lista real (não AsReadOnly): o EF precisa de escrever na coleção
    // de navegação para o fixup de UserInviteRole — leitores externos só
    // enxergam a interface.
    public IReadOnlyCollection<UserInviteRole> RoleAssignments => _roles;

    private UserInvite() { }

    public static UserInvite Create(
        string email, string tokenHash, DateTime expiresAt, Guid createdBy,
        IEnumerable<string> roles, string? notes = null)
    {
        var invite = new UserInvite
        {
            Email = NormalizeEmail(email),
            TokenHash = RequireTokenHash(tokenHash),
            ExpiresAt = RequireFutureExpiry(expiresAt),
            CreatedBy = createdBy == Guid.Empty
                ? throw new ArgumentException("O id do convidante é obrigatório.", nameof(createdBy))
                : createdBy,
            Status = InviteStatus.Pending,
            Notes = notes?.Trim()
        };

        var distinctRoles = roles.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (distinctRoles.Length == 0)
            throw new ArgumentException("Ao menos uma função é obrigatória.", nameof(roles));

        foreach (var role in distinctRoles)
            invite._roles.Add(UserInviteRole.Assign(invite.Id, role));

        return invite;
    }

    public bool IsExpired(DateTime utcNow)
        => Status == InviteStatus.Pending && ExpiresAt <= utcNow;

    public void MarkExpired()
    {
        if (Status != InviteStatus.Pending) return;
        Status = InviteStatus.Expired;
        Touch();
    }

    /// <summary>Aceite pelo link (token obrigatório) — provisiona conta inactiva noutro passo.</summary>
    public void Accept(string tokenHash, DateTime utcNow)
    {
        EnsurePending();
        EnsureNotExpired(utcNow);
        EnsureHash(tokenHash);

        Status = InviteStatus.Accepted;
        DecidedAt = utcNow;
        Touch();
    }

    /// <summary>Recusa pelo link — terminal.</summary>
    public void Reject(string tokenHash, DateTime utcNow)
    {
        EnsurePending();
        EnsureNotExpired(utcNow);
        EnsureHash(tokenHash);

        Status = InviteStatus.Rejected;
        DecidedAt = utcNow;
        Touch();
    }

    /// <summary>Valida a activação (definição de password) — não altera estado.</summary>
    public void EnsureActivatable(string tokenHash, DateTime utcNow)
    {
        if (Status != InviteStatus.Accepted)
            throw new InvalidOperationException(
                $"Apenas convites aceites podem ser activados (atual: {Status}).");
        if (ExpiresAt <= utcNow)
            throw new InvalidOperationException("O convite expirou.");
        EnsureHash(tokenHash);
    }

    /// <summary>Accepted → Activated — single-use, torna a conta utilizável.</summary>
    public void MarkActivated()
    {
        if (Status != InviteStatus.Accepted)
            throw new InvalidOperationException(
                $"Apenas convites aceites podem ser activados (atual: {Status}).");

        Status = InviteStatus.Activated;
        Touch();
    }

    /// <summary>Actualiza as roles — só em Pending (replace físico).</summary>
    public void SetRoles(IEnumerable<string> roles)
    {
        if (Status != InviteStatus.Pending)
            throw new InvalidOperationException("Convite não está pendente.");

        var distinct = roles.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (distinct.Length == 0)
            throw new ArgumentException("Ao menos uma função é obrigatória.", nameof(roles));

        _roles.Clear();
        foreach (var role in distinct)
            _roles.Add(UserInviteRole.Assign(Id, role));

        Touch();
    }

    /// <summary>
    /// Reemissão de token para convite pendente (reenviar): o token
    /// trafega em claro só no envio — a BD guarda o hash, por isso
    /// reenviar exige rotacionar. O link anterior morre.
    /// </summary>
    public void RotateToken(string tokenHash, DateTime utcNow)
    {
        if (Status != InviteStatus.Pending)
            throw new InvalidOperationException(
                $"Apenas convites pendentes podem ser reenviados (atual: {Status}).");
        if (IsExpired(utcNow))
            throw new InvalidOperationException("O convite expirou. Cancele e crie um novo.");

        TokenHash = RequireTokenHash(tokenHash);
        Touch();
    }

    /// <summary>Cancela um convite pendente — terminal.</summary>
    public void Cancel(DateTime utcNow)
    {
        if (Status != InviteStatus.Pending)
            throw new InvalidOperationException(
                $"Apenas convites pendentes podem ser cancelados (atual: {Status}).");

        Status = InviteStatus.Cancelled;
        DecidedAt = utcNow;
        Touch();
    }

    private void EnsurePending()
    {
        if (Status != InviteStatus.Pending)
            throw new InvalidOperationException(
                $"Apenas convites pendentes podem ser decididos (atual: {Status}).");
    }

    private void EnsureNotExpired(DateTime utcNow)
    {
        if (ExpiresAt <= utcNow)
        {
            MarkExpired();
            throw new InvalidOperationException("O convite expirou.");
        }
    }

    /// <summary>Regista a conta provisionada no aceite — só uma vez, só em Accepted.</summary>
    public void SetAcceptedUser(Guid userId)
    {
        if (Status != InviteStatus.Accepted)
            throw new InvalidOperationException(
                "O utilizador só pode ser associado após o aceite.");
        if (userId == Guid.Empty)
            throw new ArgumentException("O id do utilizador é obrigatório.", nameof(userId));
        if (AcceptedUserId.HasValue && AcceptedUserId != userId)
            throw new InvalidOperationException("O convite já foi associado a outro utilizador.");

        AcceptedUserId ??= userId;
        Touch();
    }

    /// <summary>Comparação constant-time do hash do token — sem efeito colateral.</summary>
    public bool TokenMatches(string tokenHash)
    {
        var expected = Encoding.UTF8.GetBytes(TokenHash);
        var actual = Encoding.UTF8.GetBytes(tokenHash ?? string.Empty);
        return expected.Length == actual.Length
            && CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    /// <summary>Comparação constant-time do hash — nunca expõe timing do token.</summary>
    private void EnsureHash(string tokenHash)
    {
        if (!TokenMatches(tokenHash))
            throw new UnauthorizedAccessException("O token do convite é inválido.");
    }

    private static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("Um e-mail válido é obrigatório.", nameof(email));

        return email.Trim().ToLowerInvariant();
    }

    private static string RequireTokenHash(string tokenHash)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("O hash do token é obrigatório.", nameof(tokenHash));

        return tokenHash;
    }

    private static DateTime RequireFutureExpiry(DateTime expiresAt)
    {
        if (expiresAt <= AppTimeProvider.Current.GetUtcNow().UtcDateTime)
            throw new ArgumentException("A expiração deve estar no futuro.", nameof(expiresAt));

        return expiresAt;
    }
}
