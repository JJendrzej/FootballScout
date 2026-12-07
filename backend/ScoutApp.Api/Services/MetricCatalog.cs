using ScoutApp.Api.Domain;

namespace ScoutApp.Api.Services;

///<summary>Dla jakich zawodników metryka ma sens</summary>
public enum MetricScope
{
    All,
    Outfield,
    Goalkeeper
}

public sealed record MetricDefinition(
    string Key,
    string Label,
    string Unit,
    string Group,
    int Decimals,
    bool HigherIsBetter,
    Func<PlayerSeasonStats, double?> Selector,
    MetricScope Scope = MetricScope.All)
{
    public bool AppliesTo(Position position) => Scope switch
    {
        MetricScope.Outfield => position != Position.Goalkeeper,
        MetricScope.Goalkeeper => position == Position.Goalkeeper,
        _ => true,
    };
}

///<summary>
///Miejsce, w którym definiuje metryki pokazywane w aplikacji:
///jak je liczyć z agregatu sezonowego, jak je podpisać i czy "więcej = lepiej".
///Frontend pobiera ten katalog z /api/meta, więc dodanie metryki to zmiana tylko tutaj.
///</summary>
public static class MetricCatalog
{
    public static double? Per90(double? total, int minutes) =>
        total is null || minutes <= 0 ? null : total.Value / minutes * 90.0;

    private const MetricScope Outfield = MetricScope.Outfield;
    private const MetricScope Gk = MetricScope.Goalkeeper;

    public static readonly IReadOnlyList<MetricDefinition> All = new List<MetricDefinition>
    {
        new("goals_p90", "Gole", "/90", "Atak", 2, true, s => Per90(s.Goals, s.Minutes), Outfield),
        new("xg_p90", "xG", "/90", "Atak", 2, true, s => Per90(s.Xg, s.Minutes), Outfield),
        new("shots_p90", "Strzały", "/90", "Atak", 2, true, s => Per90(s.Shots, s.Minutes), Outfield),
        new("assists_p90", "Asysty", "/90", "Kreowanie", 2, true, s => Per90(s.Assists, s.Minutes), Outfield),
        new("key_passes_p90", "Kluczowe podania", "/90", "Kreowanie", 2, true, s => Per90(s.KeyPasses, s.Minutes), Outfield),
        new("dribbles_p90", "Udane dryblingi", "/90", "Kreowanie", 2, true, s => Per90(s.SuccessfulDribbles, s.Minutes), Outfield),

        new("save_pct", "Skuteczność obron", "%", "Bramkarz", 1, true,
            s => s.ShotsOnTargetFaced > 0 ? 100.0 * s.Saves / s.ShotsOnTargetFaced : (double?)null, Gk),
        //xG celnych strzałów minus gole stracone po strzałach (bez samobójczych). > 0 = broni ponad oczekiwania
        new("goals_prevented_p90", "Gole uratowane (xG)", "/90", "Bramkarz", 2, true,
            s => s.ShotsOnTargetFaced > 0 ? Per90(s.XgOnTargetFaced - (s.ShotsOnTargetFaced - s.Saves), s.Minutes) : null, Gk),
        new("goals_conceded_p90", "Stracone gole", "/90", "Bramkarz", 2, false, s => Per90(s.GoalsConceded, s.Minutes), Gk),
        new("clean_sheet_pct", "Czyste konta", "% meczów", "Bramkarz", 0, true,
            s => s.FullMatches > 0 ? 100.0 * s.CleanSheets / s.FullMatches : (double?)null, Gk),
        new("shots_faced_p90", "Celne strzały rywali", "/90", "Bramkarz", 2, true, s => Per90(s.ShotsOnTargetFaced, s.Minutes), Gk),
        new("claims_p90", "Przejęte piłki", "/90", "Bramkarz", 2, true, s => Per90(s.Claims, s.Minutes), Gk),
        new("sweeper_p90", "Wyjścia z bramki", "/90", "Bramkarz", 2, true, s => Per90(s.SweeperActions, s.Minutes), Gk),

        new("pass_accuracy", "Celność podań", "%", "Podania", 1, true,
            s => s.PassesAttempted > 0 ? 100.0 * s.PassesCompleted / s.PassesAttempted : (double?)null),
        new("progressive_passes_p90", "Podania progresywne", "/90", "Podania", 2, true, s => Per90(s.ProgressivePasses, s.Minutes), Outfield),
        new("tackles_p90", "Odbiory", "/90", "Obrona", 2, true, s => Per90(s.Tackles, s.Minutes), Outfield),
        new("interceptions_p90", "Przechwyty", "/90", "Obrona", 2, true, s => Per90(s.Interceptions, s.Minutes), Outfield),
        new("pressures_p90", "Pressing", "/90", "Obrona", 1, true, s => Per90(s.Pressures, s.Minutes), Outfield),
    };

    public static readonly IReadOnlyDictionary<string, MetricDefinition> ByKey =
        All.ToDictionary(m => m.Key);

    ///<summary>Maksymalna liczba osi na radarze</summary>
    public const int RadarSize = 8;

    ///<summary>
    ///Metryki radaru dobrane do roli na pozycji
    ///Na radar trafia pierwszych <see cref="RadarSize"/> metryk, dla których zawodnik ma wartość
    ///</summary>
    public static readonly IReadOnlyDictionary<Position, string[]> RadarProfiles =
        new Dictionary<Position, string[]>
        {
            [Position.Goalkeeper] = ["save_pct", "goals_prevented_p90", "goals_conceded_p90", "clean_sheet_pct", "claims_p90", "sweeper_p90", "pass_accuracy"],
            [Position.CentreBack] = ["tackles_p90", "interceptions_p90", "pass_accuracy", "progressive_passes_p90", "pressures_p90", "xg_p90", "dribbles_p90", "key_passes_p90"],
            [Position.FullBack] = ["tackles_p90", "interceptions_p90", "key_passes_p90", "progressive_passes_p90", "dribbles_p90", "pressures_p90", "assists_p90", "pass_accuracy"],
            [Position.DefensiveMidfielder] = ["tackles_p90", "interceptions_p90", "pass_accuracy", "progressive_passes_p90", "pressures_p90", "key_passes_p90", "xg_p90", "dribbles_p90"],
            [Position.CentralMidfielder] = ["progressive_passes_p90", "key_passes_p90", "pass_accuracy", "pressures_p90", "tackles_p90", "dribbles_p90", "xg_p90", "assists_p90"],
            [Position.AttackingMidfielder] = ["goals_p90", "xg_p90", "shots_p90", "assists_p90", "key_passes_p90", "dribbles_p90", "progressive_passes_p90", "pressures_p90"],
            [Position.Winger] = ["goals_p90", "xg_p90", "assists_p90", "key_passes_p90", "dribbles_p90", "shots_p90", "pressures_p90", "progressive_passes_p90"],
            [Position.Forward] = ["goals_p90", "xg_p90", "shots_p90", "assists_p90", "key_passes_p90", "dribbles_p90", "pressures_p90", "pass_accuracy"],
        };
}
