namespace AEI.Domain.Signals;

/// <summary>
/// Plataforma de origem de sinais públicos (Facebook, X, TikTok, YouTube,
/// notícias, web). Dado de referência semeado — o código identifica o
/// coletor que a suporta.
/// </summary>
public class SocialPlatform
{
    public int Id { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string? ApiStatus { get; private set; }   // available|requires_credentials|restricted

    private SocialPlatform() { }

    public SocialPlatform(string code, string name, string? apiStatus = null)
    {
        Code = code;
        Name = name;
        ApiStatus = apiStatus;
    }
}
