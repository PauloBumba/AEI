namespace AEI.Domain.Signals;

/// <summary>
/// Alvo monitorizado por um coletor social — página/canal/perfil/termo.
/// Kind: page|channel|profile|term|keyword|event|theme. Pode estar ligado
/// a uma candidatura (CandidateId) ou partido. Active=false = pausado.
/// </summary>
public class MonitorTarget
{
    public int Id { get; private set; }
    public int PlatformId { get; private set; }
    public SocialPlatform? Platform { get; private set; }
    public string Kind { get; private set; } = "";
    public string Reference { get; private set; } = "";
    public string? DisplayName { get; private set; }
    public int? CandidateId { get; private set; }
    public int? PartyId { get; private set; }
    public bool Active { get; private set; } = true;

    private MonitorTarget() { }

    public MonitorTarget(int platformId, string kind, string reference,
        string? displayName = null, int? candidateId = null,
        int? partyId = null, bool active = true)
    {
        PlatformId = platformId;
        Kind = kind;
        Reference = reference;
        DisplayName = displayName;
        CandidateId = candidateId;
        PartyId = partyId;
        Active = active;
    }

    /// <summary>
    /// Actualiza campos mutáveis. Kind e Reference são imutáveis após
    /// criação — mudar a referência partia a continuidade do coletor
    /// (criar um alvo novo em vez de redefinir o existente).
    /// </summary>
    public void Update(string? displayName, int? candidateId,
        int? partyId, bool active)
    {
        DisplayName = displayName;
        CandidateId = candidateId;
        PartyId = partyId;
        Active = active;
    }
}
