namespace AEI.Application.Identity.Authentication;

public sealed record RegisterUserRequest(string Email, string DisplayName, string Password);
public sealed record LoginRequest(string Email, string Password);

/// <summary>
/// Quem é o usuário na sessão. <c>DisplayName</c> viaja no cookie como claim
/// própria — o /auth/me lê CLAIM, não o banco.
/// </summary>
public sealed record AuthenticatedUser(
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyCollection<string> Roles);

public sealed record AuthenticationResult(AuthenticatedUser User);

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
/// Porta do fluxo de autenticação. A implementação (Infrastructure) usa o
/// ASP.NET Core Identity (UserManager/RoleManager) por cima do AeiDbContext;
/// a emissão do cookie é responsabilidade do controller.
/// </summary>
public interface IIdentityAuthenticationService
{
    Task<OperationResult> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default);
    Task<LoginOutcome> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
