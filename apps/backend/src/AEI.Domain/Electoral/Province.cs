namespace AEI.Domain.Electoral;

/// <summary>
/// Província de Angola — dado de referência (INE/CNE). Chave int porque
/// herda o schema legado (tabelas PascalCase já em produção).
/// </summary>
public class Province
{
    public int Id { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string? Capital { get; private set; }
    public long? Population { get; private set; }

    private Province() { }

    public Province(string code, string name, string? capital = null, long? population = null)
    {
        Code = code;
        Name = name;
        Capital = capital;
        Population = population;
    }
}
