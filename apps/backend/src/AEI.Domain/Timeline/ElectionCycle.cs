namespace AEI.Domain.Timeline;

/// <summary>
/// Ciclo eleitoral — ex.: "Ciclo 2027" (DOMAIN_MODEL.md §3).
/// Agrupa várias Elections (presidenciais, autárquicas...).
/// </summary>
public class ElectionCycle
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public int StartYear { get; private set; }
    public int EndYear { get; private set; }

    private ElectionCycle() { }

    public ElectionCycle(string name, int startYear, int endYear)
    {
        Name = name;
        StartYear = startYear;
        EndYear = endYear;
    }
}
