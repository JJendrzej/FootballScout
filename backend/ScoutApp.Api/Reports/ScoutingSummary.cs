using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Reports;

///<summary>
///automatyczne podsumowanie statystyk do raportu: najmocniejsze i najsłabsze metryki zawodnika 
///na tle grupy pozycji (po percentylu)
///</summary>
public static class ScoutingSummary
{
    public const int Count = 3;
    //progi jak kolory pasków percentyli w aplikacji: >= 66 wysoko, < 33 nisko
    public const double StrongFrom = 66;
    public const double WeakBelow = 33;

    ///<summary>do 3 metryk z najwyższym percentylem od 66</summary>
    public static IReadOnlyList<MetricValueDto> Strengths(IEnumerable<MetricValueDto> metrics) =>
        metrics.Where(m => m.Value is not null && m.Percentile >= StrongFrom)
            .OrderByDescending(m => m.Percentile)
            .Take(Count)
            .ToList();

    ///<summary>do 3 metrk z najniższym percentylem poniżej 33</summary>
    public static IReadOnlyList<MetricValueDto> Weaknesses(IEnumerable<MetricValueDto> metrics) =>
        metrics.Where(m => m.Value is not null && m.Percentile < WeakBelow)
            .OrderBy(m => m.Percentile)
            .Take(Count)
            .ToList();
}
