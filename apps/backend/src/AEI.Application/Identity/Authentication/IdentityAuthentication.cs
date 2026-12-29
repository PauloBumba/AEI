namespace AEI.Application.Identity.Authentication;

public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshSessionRequest(string RefreshToken);

/// <summary>
/// Quem é o usuário na sessão. <c>DisplayName</c> e <c>SessionId</c> viajam
/// no cookie como claims próprias — o /auth/me lê CLAIM, não o banco; o
/// SessionId é o que o ActiveSessionMiddleware confere a cada request.
/// </summary>
public sealed record AuthenticatedUser(
    Guid UserId,
    Guid SessionId,
    string Email,
    string DisplayName,
    IReadOnlyCollection<string> Roles);

public sealed record AuthenticationResult(
    AuthenticatedUser User,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);

public sealed record OperationResult(bool Succeeded, IReadOnlyCollection<string> Errors)
{
    public static OperationResult Success() => new(true, []);
    public static OperationResult Failure(params string[] errors) => new(false, errors);
}

/// <summary>
/// Motivo da recusa do login. Senha errada e conta inexistente produzem a
/// MESMA resposta (anti-enumeração): <see cref="InvalidCredentials"/>.
/// </summary>
public enum LoginFailure
{
    InvalidCredentials,
    AccountUnavailable
}

public sealed record LoginOutcome(AuthenticationResult? Authentication, LoginFailure? Failure)
{
    public static LoginOutcome Success(AuthenticationResult authentication) => new(authentication, null);

    public static LoginOutcome Failed(LoginFailure failure) => new(null, failure);
}

/// <summary>
/// Autoedição do perfil — o próprio utilizador muda o nome de exibição.
/// O e-mail não muda aqui (mesma regra do InfraControl F29-T002).
/// </summary>
public sealed record UpdateProfileRequest(Guid UserId, string DisplayName);

/// <summary>
/// Porta do fluxo de autenticação. A implementação (Infrastructure) usa o
/// ASP.NET Core Identity (UserManager) por cima do AeiDbContext + a tabela
/// UserSessions; a emissão do cookie é responsabilidade do controller.
/// O registo de contas é exclusivo do fluxo de convite (UserInvite).
/// </summary>
public interface IIdentityAuthenticationService
{
    /// <summary>Login por e-mail+password — cria UserSession e emite refresh token.</summary>
    Task<LoginOutcome> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    /// <summary>Roda o refresh token (uso único — o hash antigo morre) e devolve nova sessão.</summary>
    Task<AuthenticationResult?> RefreshAsync(RefreshSessionRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Logout: revoga a sessão do refresh token, a sessão actual (sid do
    /// cookie) ou todas as do utilizador quando nenhum identificador vem.
    /// </summary>
    Task LogoutAsync(Guid userId, string? refreshToken, Guid? currentSessionId, CancellationToken cancellationToken = default);

    /// <summary>Auto-serviço: o próprio utilizador edita o nome de exibição.</summary>
    Task<OperationResult> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default);
}
