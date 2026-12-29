namespace AEI.Domain.Electoral;

/// <summary>Eleição — presidencial, legislativas, provinciais, autárquicas.</summary>
public class Election
{
    public int Id { get; private set; }
    public int Year { get; private set; }
    public string Type { get; private set; } = "";
    public DateTime? FirstRoundDate { get; private set; }
    public DateTime? SecondRoundDate { get; private set; }
    public string? OfficialSource { get; private set; }

    private Election() { }

    public Election(int year, string type, DateTime? firstRoundDate = null,
        DateTime? secondRoundDate = null, string? officialSource = null)
    {
        Year = year;
        Type = type;
        FirstRoundDate = firstRoundDate;
        SecondRoundDate = secondRoundDate;
        OfficialSource = officialSource;
    }
}
