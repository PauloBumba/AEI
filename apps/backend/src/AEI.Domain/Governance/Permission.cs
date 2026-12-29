namespace AEI.Domain.Governance;

/// <summary>
/// Permissão associada a um papel — ex.: results.write, sources.manage
/// (DOMAIN_MODEL.md §7).
/// </summary>
public class Permission
{
    public int Id { get; private set; }
    public int RoleId { get; private set; }
    public Role? Role { get; private set; }
    public string Name { get; private set; } = "";

    private Permission() { }

    public Permission(int roleId, string name)
    {
        RoleId = roleId;
        Name = name;
    }
}
