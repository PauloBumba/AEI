namespace AEI.Domain.Territorial;

/// <summary>
/// Unidade geográfica administrativa — província, município, comuna,
/// cidade, localidade (DOMAIN_MODEL.md §5). Self-reference Parent para
/// a hierarquia. Chave int: schema legado PascalCase.
/// </summary>
public class GeographicUnit
{
    public int Id { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Level { get; private set; } = ""; // province|municipality|commune|city|locality
    public int? ParentId { get; private set; }
    public GeographicUnit? Parent { get; private set; }
    public List<GeographicUnit> Children { get; private set; } = [];

    private GeographicUnit() { }

    public GeographicUnit(string code, string name, string level, int? parentId = null)
    {
        Code = code;
        Name = name;
        Level = level;
        ParentId = parentId;
    }
}
