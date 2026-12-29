namespace AEI.Domain.Research;

/// <summary>
/// Provider de IA configurável — a cadeia de LLM/embedding é dirigida por
/// Priority + Enabled + budget mensal. SecretRef referencia o segredo por
/// NOME de variável de ambiente — a key nunca fica em claro na BD.
/// </summary>
public class AiProvider
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Kind { get; private set; } = "";          // manual|local|cloud|embedding
    public string? Endpoint { get; private set; }
    public string? Model { get; private set; }
    public string? SecretRef { get; private set; }
    public int Priority { get; private set; } = 100;
    public bool Enabled { get; private set; } = true;
    public long? MonthlyTokenBudget { get; private set; }
    public long TokensUsedThisMonth { get; private set; }
    public string? LastError { get; private set; }
    public DateTime? LastUsedAt { get; private set; }

    private AiProvider() { }

    public AiProvider(string name, string kind, int priority = 100,
        string? endpoint = null, string? model = null, string? secretRef = null,
        bool enabled = true, long? monthlyTokenBudget = null)
    {
        Name = name;
        Kind = kind;
        Priority = priority;
        Endpoint = endpoint;
        Model = model;
        SecretRef = secretRef;
        Enabled = enabled;
        MonthlyTokenBudget = monthlyTokenBudget;
    }

    /// <summary>Diagnóstico de uso — melhor esforço, nunca bloqueia a resposta.</summary>
    public void RecordUsage(long tokens, string? error, DateTime now)
    {
        LastUsedAt = now;
        LastError = error;
        TokensUsedThisMonth += tokens;
    }
}
