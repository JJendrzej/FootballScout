using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Services;

///<summary>
///Odpowiednik MetricCatalog dla meczu
///statystyka pojedynczego meczu w historii zawodnika
///</summary>
public sealed record MatchStatDefinition(
    string Key, string Label, string Short, string? Group,
    Func<PlayerMatchStats, double?> Value, int Decimals = 0, string Unit = "");

///<summary>
///katalog statystyk meczowych: które liczby pokazać w wierszu listy (zależnie od grupy pozycji)
///i w jakiej kolejności pokazać szczegóły po rozwinięciu (kolejność grup jak w profilu)
///</summary>
public static class MatchStatCatalog
{
    public static readonly IReadOnlyList<MatchStatDefinition> All =
    [
        //atak
        new("xg", "xG", "xG", MetricCatalog.Attack, s => s.Xg, 2),
        new("shots", "Strzały", "strz.", MetricCatalog.Attack, s => s.Shots),
        new("shots_on_target", "Strzały celne", "cel.", MetricCatalog.Attack, s => s.ShotsOnTarget),
        //kreowanie
        new("xa", "xA", "xA", MetricCatalog.Creation, s => s.Xa, 2),
        new("key_passes", "Kluczowe podania", "kl. pod.", MetricCatalog.Creation, s => s.KeyPasses),
        new("passes_into_box", "Podania w pole karne", "w pole k.", MetricCatalog.Creation, s => s.PassesIntoBox),
        new("crosses_completed", "Celne dośrodkowania", "dośr.", MetricCatalog.Creation, s => s.CrossesCompleted),
        //gra z piłką
        new("pass_accuracy", "Celność podań", "pod.", MetricCatalog.OnBall, s => Percent(s.PassesCompleted, s.PassesAttempted), 0, "%"),
        new("progressive_passes", "Podania progresywne", "prog.", MetricCatalog.OnBall, s => s.ProgressivePasses),
        new("progressive_carries", "Progresywne prowadzenia", "prow.", MetricCatalog.OnBall, s => s.ProgressiveCarries),
        new("successful_dribbles", "Udane dryblingi", "drybl.", MetricCatalog.OnBall, s => s.SuccessfulDribbles),
        new("ball_losses", "Straty", "strat.", MetricCatalog.OnBall, s => s.BallLosses),
        //obrona
        new("tackles_won", "Wygrane odbiory", "odb.", MetricCatalog.Defence, s => s.TacklesWon),
        new("interceptions", "Przechwyty", "prz.", MetricCatalog.Defence, s => s.Interceptions),
        new("ball_recoveries", "Odzyskane piłki", "odz.", MetricCatalog.Defence, s => s.BallRecoveries),
        new("clearances", "Wybicia", "wyb.", MetricCatalog.Defence, s => s.Clearances),
        new("blocks", "Bloki", "blok.", MetricCatalog.Defence, s => s.Blocks),
        new("pressures", "Pressing", "press.", MetricCatalog.Defence, s => s.Pressures),
        //gra w powietrzu
        new("aerials_won", "Wygrane pojedynki w powietrzu", "pow.", MetricCatalog.Aerial, s => s.AerialsWon),
        new("aerial_win_pct", "Skuteczność w powietrzu", "pow. %", MetricCatalog.Aerial, s => Percent(s.AerialsWon, s.AerialsWon + s.AerialsLost), 0, "%"),
        //bramkarz
        new("saves", "Obrony", "obr.", MetricCatalog.ShotStopping, s => s.Saves),
        new("goals_conceded", "Stracone gole", "str.", MetricCatalog.ShotStopping, s => s.GoalsConceded),
        new("shots_on_target_faced", "Celne strzały rywali", "cel. rywali", MetricCatalog.ShotStopping, s => s.ShotsOnTargetFaced),
        new("xg_faced", "xG strzałów rywali", "xG rywali", MetricCatalog.ShotStopping, s => s.XgFaced, 2),
        new("claims", "Przejęte piłki", "przej.", MetricCatalog.GkDistribution, s => s.Claims),
        new("sweeper_actions", "Wyjścia z bramki", "wyj.", MetricCatalog.GkDistribution, s => s.SweeperActions),
        new("gk_pass_accuracy", "Celność podań", "pod.", MetricCatalog.GkDistribution, s => Percent(s.PassesCompleted, s.PassesAttempted), 0, "%"),
        //tylko w wierszu listy (sumy dwóch statystyk)
        new("tackles_interceptions", "Wygrane odbiory i przechwyty", "odb.+prz.", null, s => s.TacklesWon + s.Interceptions),
        new("xg_xa", "xG + xA", "xG+xA", null, s => s.Xg + s.Xa, 2),
    ];

    public static readonly IReadOnlyDictionary<string, MatchStatDefinition> ByKey = All.ToDictionary(d => d.Key);

    ///<summary>liczby w wierszu listy, dobrane do roli na pozycji</summary>
    public static readonly IReadOnlyDictionary<Position, string[]> Highlights =
        new Dictionary<Position, string[]>
        {
            [Position.Goalkeeper] = ["saves", "goals_conceded"],
            [Position.CentreBack] = ["tackles_interceptions", "clearances", "aerials_won"],
            [Position.FullBack] = ["tackles_interceptions", "crosses_completed", "key_passes"],
            [Position.DefensiveMidfielder] = ["tackles_interceptions", "ball_recoveries", "pass_accuracy"],
            [Position.CentralMidfielder] = ["pass_accuracy", "progressive_passes", "key_passes"],
            [Position.AttackingMidfielder] = ["xg_xa", "key_passes", "successful_dribbles"],
            [Position.Winger] = ["xg_xa", "key_passes", "successful_dribbles"],
            [Position.Forward] = ["xg", "shots", "shots_on_target"],
        };

    public static IReadOnlyList<MatchStatDefinition> HighlightsFor(Position position) =>
        Highlights[position].Select(k => ByKey[k]).ToList();

    ///<summary>szczegóły meczu: statystyki z grup, w kolejności grup dla pozycji (jak w profilu)</summary>
    public static IReadOnlyList<MatchStatDefinition> DetailsFor(Position position) =>
        MetricCatalog.GroupOrder[position]
            .SelectMany(group => All.Where(d => d.Group == group))
            .ToList();

    private static double? Percent(int part, int total) =>
        total == 0 ? null : Math.Round(100.0 * part / total, 0);
}
