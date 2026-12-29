namespace AEI.Domain.Territorial;

/// <summary>
/// Vigência territorial de uma unidade — a mesma unidade pode mudar de
/// geometria/pai ao longo do tempo (DOMAIN_MODEL.md §5). Resultados
/// eleitorais referenciam a TerritoryVersion vigente na data da eleição,
/// nunca a unidade "atual".
/// </summary>
public class TerritoryVersion
{
    public int Id { get; private set; }
    public int UnitId { get; private set; }
    public GeographicUnit? Unit { get; private set; }
    public DateTime ValidFrom { get; private set; }
    public DateTime? ValidTo { get; private set; }
    public string? GeometryReference { get; private set; } // PostGIS geography
    public string? SourceReference { get; private set; }

    private TerritoryVersion() { }

    public TerritoryVersion(int unitId, DateTime validFrom,
        DateTime? validTo = null, string? geometryReference = null,
        string? sourceReference = null)
    {
        UnitId = unitId;
        ValidFrom = validFrom;
        ValidTo = validTo;
        GeometryReference = geometryReference;
        SourceReference = sourceReference;
    }

    /// <summary>Vigente numa data: valid_from &lt;= at &lt; valid_to (ou sem fim).</summary>
    public bool IsValidAt(DateTime at)
        => ValidFrom <= at && (ValidTo is null || at < ValidTo.Value);

    /// <summary>
    /// Fecha a vigência — só uma versão aberta (ValidTo nula) pode ser
    /// fechada, e o fecho tem de ser posterior ao início.
    /// </summary>
    public void Close(DateTime validTo)
    {
        if (ValidTo is not null)
            throw new InvalidOperationException(
                "Vigência já fechada — geografia é append-only.");
        if (validTo <= ValidFrom)
            throw new ArgumentException(
                "ValidTo tem de ser posterior a ValidFrom.");
        ValidTo = validTo;
    }
}
