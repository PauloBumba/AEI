namespace AEI.Domain.Electoral;

/// <summary>
/// Resultado eleitoral oficial (fonte CNE) — nome canónico do
/// DOMAIN_MODEL.md; mapeado à tabela legada "OfficialResults".
/// Linha por (eleição, província?, candidatura, ronda, categoria de voto).
///
/// Versionamento (colunas Version/SupersedesId/VoteCategory adicionadas
/// pela migração AddElectoralResultVersioning): nunca UPDATE destrutivo —
/// uma nova publicação cria linha nova que aponta a anterior via
/// SupersedesId. `TerritoryVersion` fica para quando a geografia
/// histórica chegar (GEOGRAPHY_STRATEGY).
/// </summary>
public class ElectoralResult
{
    public int Id { get; private set; }
    public int ElectionId { get; private set; }
    public Election? Election { get; private set; }
    public int? ProvinceId { get; private set; }
    public Province? Province { get; private set; }
    public int? CandidacyId { get; private set; }
    public Candidacy? Candidacy { get; private set; }
    public int? Round { get; private set; }
    public long? Votes { get; private set; }
    public decimal? Percentage { get; private set; }
    public string? SourceReference { get; private set; }
    public DateTime? PublishedAt { get; private set; }

    /// <summary>Versão da publicação: provisorio|definitivo|retificado.</summary>
    public string? Version { get; private set; }
    /// <summary>Categoria de voto: validos|brancos|nulos|comparecimento.</summary>
    public string? VoteCategory { get; private set; }
    /// <summary>Resultado anterior que esta versão substitui (nunca UPDATE).</summary>
    public int? SupersedesId { get; private set; }
    public ElectoralResult? Supersedes { get; private set; }

    private ElectoralResult() { }

    public ElectoralResult(int electionId, int? candidacyId, int? provinceId = null,
        int? round = null, long? votes = null, decimal? percentage = null,
        string? sourceReference = null, DateTime? publishedAt = null,
        string? version = null, string? voteCategory = null, int? supersedesId = null)
    {
        ElectionId = electionId;
        CandidacyId = candidacyId;
        ProvinceId = provinceId;
        Round = round;
        Votes = votes;
        Percentage = percentage;
        SourceReference = sourceReference;
        PublishedAt = publishedAt;
        Version = version;
        VoteCategory = voteCategory;
        SupersedesId = supersedesId;
    }
}
