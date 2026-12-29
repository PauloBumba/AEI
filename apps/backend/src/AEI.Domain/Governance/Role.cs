namespace AEI.Domain.Governance;

/// <summary>
/// Papel de governação — viewer|editor|admin|operator|reviewer.
/// O modelo de permissões do Identity novo (AeiRoles) é a fonte de
/// autorização efectiva; estas tabelas são o registo legado de RBAC
/// de domínio (DOMAIN_MODEL.md §7), mantidas para leitura/auditoria.
/// </summary>
public class Role
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public List<Permission> Permissions { get; private set; } = [];

    private Role() { }

    public Role(string name, string description = "")
    {
        Name = name;
        Description = description;
    }
}
