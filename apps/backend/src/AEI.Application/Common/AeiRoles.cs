namespace AEI.Application.Common;

/// <summary>
/// Roles do sistema (strings — o Identity guarda-as como IdentityRole).
/// Fonte única para controllers, bootstrap e testes.
/// </summary>
public static class AeiRoles
{
    public const string Admin = "Admin";
    public const string Operator = "Operator";
    public const string Viewer = "Viewer";
}
