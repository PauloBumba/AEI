using Microsoft.AspNetCore.Identity;

namespace AEI.Infrastructure.Auth;

/// <summary>
/// Adaptador técnico para as credenciais do ASP.NET Core Identity.
/// Regras de negócio do utilizador (perfil, domínio) entram com os
/// bounded contexts seguintes.
/// </summary>
public sealed class AeiUser : IdentityUser<Guid>
{
    /// <summary>Nome de exibição — vai para o cookie como claim "displayName".</summary>
    public string? DisplayName { get; set; }
}
