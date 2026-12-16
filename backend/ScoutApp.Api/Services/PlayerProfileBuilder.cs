using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

public static class PlayerProfileBuilder
{
    ///<summary>
    ///Buduje statystyki sezonu z percentylami liczonymi względem grupy porównawczej
    ///(ta sama pozycja, <paramref name="minMinutes"/> minut)
    ///Pokazywane są tylko metryki pasujące do pozycji (bramkarz / gracz z pola)
    ///Metryki, których nie ma dla nikogo w grupie porównawczej, są pomijane
    ///</summary>
    public static SeasonStatsDto BuildSeasonStats(
        PlayerSeasonStats stats, IReadOnlyCollection<PlayerSeasonStats> peers, int minMinutes, Position position)
    {
        var metrics = new List<MetricValueDto>();
        foreach (var m in MetricCatalog.All.Where(m => m.AppliesTo(position)))
        {
            var value = m.Selector(stats);
            var population = peers
                .Select(m.Selector)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToList();

            if (value is null && population.Count == 0)
                continue; //brak danych w tym źródle - nie pokazuje pustej metryki

            double? percentile = value is double v
                ? Statistics.PercentileRank(population, v, m.HigherIsBetter)
                : null;

            metrics.Add(new MetricValueDto(m.Key, m.Label, m.Unit, m.Group, m.Decimals, value,
                percentile is double p ? (double?)Math.Round(p, 1) : null));
        }

        //Grupy w kolejności ważnej dla pozycji; OrderBy jest stabilne, więc w grupie zostaje kolejność z katalogu
        var groupOrder = MetricCatalog.GroupOrder[position];
        int GroupRank(string group)
        {
            var i = Array.IndexOf(groupOrder, group);
            return i >= 0 ? i : groupOrder.Length;
        }
        var orderedMetrics = metrics.OrderBy(m => GroupRank(m.Group)).ToList();

        return new SeasonStatsDto(
            stats.Season, stats.Competition, stats.Matches, stats.Minutes, stats.Goals, stats.Assists,
            stats.CleanSheets, stats.GoalsConceded, stats.YellowCards, stats.RedCards,
            BelowMinimumMinutes: stats.Minutes < minMinutes,
            ComparisonGroupSize: peers.Count,
            MinMinutes: minMinutes,
            Metrics: orderedMetrics);
    }

    ///<summary>Pierwsze metryki z profilu pozycji, dla których zawodnik ma wartość</summary>
    public static IReadOnlyList<string> RadarKeys(Position position, SeasonStatsDto? stats)
    {
        if (stats is null) return [];
        var available = stats.Metrics.Where(m => m.Value is not null).Select(m => m.Key).ToHashSet();
        return MetricCatalog.RadarProfiles[position]
            .Where(available.Contains)
            .Take(MetricCatalog.RadarSize)
            .ToList();
    }
}
