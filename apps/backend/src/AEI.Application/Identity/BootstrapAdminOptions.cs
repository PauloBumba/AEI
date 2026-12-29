namespace AEI.Application.Identity;

/// <summary>
/// Opções do bootstrap do admin inicial (lidas de configuração
/// <c>AEI:Admin:*</c>). Sem credenciais configuradas o bootstrap não corre.
/// </summary>
public sealed class BootstrapAdminOptions
{
    public const string SectionName = "AEI:Admin";

    public string? Email { get; set; }
    public string? Password { get; set; }
    public string DisplayName { get; set; } = "Administrador";
}

/// <summary>
/// Garante que existe um admin inicial. Corre no arranque da API (idempotente):
/// só cria quando não existe nenhum usuário com a role Admin.
/// </summary>
public interface IAdminBootstrapper
{
    Task EnsureAdminAsync(CancellationToken cancellationToken = default);
}
