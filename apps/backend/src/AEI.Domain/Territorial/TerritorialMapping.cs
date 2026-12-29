namespace AEI.Domain.Territorial;

/// <summary>
/// Correspondência entre códigos territoriais de épocas diferentes —
/// município que mudou de província, fusões, divisões, renomes
/// (DOMAIN_MODEL.md §5). MappingType:
/// admin_change|merge|split|rename.
/// </summary>
public class TerritorialMapping
{
    public int Id { get; private set; }
    public string FromCode { get; private set; } = "";
    public string ToCode { get; private set; } = "";
    public string MappingType { get; private set; } = "";
    public DateTime EffectiveFrom { get; private set; }
    public string? SourceReference { get; private set; }

    private TerritorialMapping() { }

    public TerritorialMapping(string fromCode, string toCode, string mappingType,
        DateTime effectiveFrom, string? sourceReference = null)
    {
        FromCode = fromCode;
        ToCode = toCode;
        MappingType = mappingType;
        EffectiveFrom = effectiveFrom;
        SourceReference = sourceReference;
    }
}
