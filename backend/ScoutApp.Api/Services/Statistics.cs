namespace ScoutApp.Api.Services;

public sealed class ScoutingOptions
{
    public string CurrentSeason { get; set; } = "2015/2016";
    public int MinMinutesForPercentiles { get; set; } = 450;
}

///<summary>Czyste funkcje statystyczne</summary>
public static class Statistics
{
    ///<summary>
    ///Ranga percentylowa wartości w populacji (0–100), remisy liczone w połowie:
    ///(liczba mniejszych + 0,5 × liczba równych) / n × 100
    ///Dla metryk "mniej = lepiej" wynik jest odwracany
    ///</summary>
    public static double? PercentileRank(IReadOnlyCollection<double> population, double value, bool higherIsBetter = true)
    {
        if (population.Count == 0) return null;

        int below = 0, equal = 0;
        foreach (var v in population)
        {
            if (Math.Abs(v - value) < 1e-9) equal++;
            else if (v < value) below++;
        }

        var pct = (below + 0.5 * equal) / population.Count * 100.0;
        return higherIsBetter ? pct : 100.0 - pct;
    }
}
