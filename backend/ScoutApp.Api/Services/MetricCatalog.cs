using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Services;

///<summary>
///Miejsce, w którym definiuje metryki pokazywane w aplikacji:
///jak je liczyć z agregatu sezonowego, jak je podpisać, do jakiej grupy należą i czy "więcej = lepiej".
///Profil zawodnika dostaje wartości metryk w SeasonStatsDto, więc dodanie metryki to zmiana tylko tutaj.
///</summary>
public static class MetricCatalog
{
    public static double? Per90(double? total, int minutes) =>
        total is null || minutes <= 0 ? null : total.Value / minutes * 90.0;

    ///<summary>Odsetek part / total (0–100), null gdy total = 0</summary>
    public static double? Pct(int part, int total) =>
        total > 0 ? 100.0 * part / total : null;

    private const MetricScope Outfield = MetricScope.Outfield;
    private const MetricScope Gk = MetricScope.Goalkeeper;

    //Grupy metryk (nagłówki tabel w profilu)
    public const string Attack = "Atak";
    public const string Creation = "Kreowanie";
    public const string OnBall = "Gra z piłką";
    public const string Defence = "Obrona";
    public const string Aerial = "Gra w powietrzu";
    public const string ShotStopping = "Obrona bramki";
    public const string GkDistribution = "Przedpole i gra nogami";

    public static readonly IReadOnlyList<MetricDefinition> All = new List<MetricDefinition>
    {
        //Atak (łączna liczba goli jest w kafelku; do porównań gole i xG bez karnych)
        new("np_goals_p90", "Gole bez karnych", "/90", Attack, 2, true, s => Per90(s.Goals - s.PenaltyGoals, s.Minutes), Outfield),
        new("npxg_p90", "npxG", "/90", Attack, 2, true, s => Per90(s.Xg - s.PenaltyXg, s.Minutes), Outfield),
        new("shots_p90", "Strzały", "/90", Attack, 2, true, s => Per90(s.Shots, s.Minutes), Outfield),
        new("shot_accuracy", "Celność strzałów", "%", Attack, 1, true, s => Pct(s.ShotsOnTarget, s.Shots), Outfield),

        //kreowanie
        new("assists_p90", "Asysty", "/90", Creation, 2, true, s => Per90(s.Assists, s.Minutes), Outfield),
        new("xa_p90", "xA", "/90", Creation, 2, true, s => Per90(s.Xa, s.Minutes), Outfield),
        new("key_passes_p90", "Kluczowe podania", "/90", Creation, 2, true, s => Per90(s.KeyPasses, s.Minutes), Outfield),
        new("passes_into_box_p90", "Podania w pole karne", "/90", Creation, 2, true, s => Per90(s.PassesIntoBox, s.Minutes), Outfield),
        new("crosses_p90", "Dośrodkowania", "/90", Creation, 2, true, s => Per90(s.Crosses, s.Minutes), Outfield),
        new("cross_accuracy", "Celność dośrodkowań", "%", Creation, 1, true, s => Pct(s.CrossesCompleted, s.Crosses), Outfield),

        //gra z piłką
        new("pass_accuracy", "Celność podań", "%", OnBall, 1, true, s => Pct(s.PassesCompleted, s.PassesAttempted), Outfield),
        new("progressive_passes_p90", "Podania progresywne", "/90", OnBall, 2, true, s => Per90(s.ProgressivePasses, s.Minutes), Outfield),
        new("progressive_carries_p90", "Progresywne prowadzenia", "/90", OnBall, 2, true, s => Per90(s.ProgressiveCarries, s.Minutes), Outfield),
        new("dribbles_p90", "Udane dryblingi", "/90", OnBall, 2, true, s => Per90(s.SuccessfulDribbles, s.Minutes), Outfield),
        new("ball_losses_p90", "Straty piłki", "/90", OnBall, 2, false, s => Per90(s.BallLosses, s.Minutes), Outfield),

        //obrona
        new("tackles_won_p90", "Wygrane odbiory", "/90", Defence, 2, true, s => Per90(s.TacklesWon, s.Minutes), Outfield),
        new("tackle_success", "Skuteczność odbiorów", "%", Defence, 1, true, s => Pct(s.TacklesWon, s.Tackles), Outfield),
        new("interceptions_p90", "Przechwyty", "/90", Defence, 2, true, s => Per90(s.Interceptions, s.Minutes), Outfield),
        new("recoveries_p90", "Odzyskane piłki", "/90", Defence, 2, true, s => Per90(s.BallRecoveries, s.Minutes), Outfield),
        new("clearances_p90", "Wybicia", "/90", Defence, 2, true, s => Per90(s.Clearances, s.Minutes), Outfield),
        new("blocks_p90", "Bloki", "/90", Defence, 2, true, s => Per90(s.Blocks, s.Minutes), Outfield),
        new("pressures_p90", "Pressing", "/90", Defence, 1, true, s => Per90(s.Pressures, s.Minutes), Outfield),

        //gra w powietrzu (w ataku i w obronie)
        new("aerials_won_p90", "Wygrane pojedynki w powietrzu", "/90", Aerial, 2, true, s => Per90(s.AerialsWon, s.Minutes), Outfield),
        new("aerial_win_pct", "Skuteczność w powietrzu", "%", Aerial, 1, true, s => Pct(s.AerialsWon, s.AerialsWon + s.AerialsLost), Outfield),

                //Bramkarz – obrona bramki
        new("save_pct", "Skuteczność obron", "%", ShotStopping, 1, true, s => Pct(s.Saves, s.ShotsOnTargetFaced), Gk),
        //xG wszystkich strzałów rywali minus gole stracone po strzałach (bez samobójczych). > 0 = traci mniej, niż wynika z xG.
        //Bez PSxG mierzy bramkarza razem z obroną i skutecznością rywali
        new("goals_prevented_p90", "Gole uratowane (vs xG)", "/90", ShotStopping, 2, true,
            s => s.XgFaced > 0 ? Per90(s.XgFaced - (s.ShotsOnTargetFaced - s.Saves), s.Minutes) : null, Gk),
        new("goals_conceded_p90", "Stracone gole", "/90", ShotStopping, 2, false, s => Per90(s.GoalsConceded, s.Minutes), Gk),
        new("clean_sheet_pct", "Czyste konta", "% meczów", ShotStopping, 0, true, s => Pct(s.CleanSheets, s.FullMatches), Gk),

        //Bramkarz – przedpole i gra nogami (ten sam wzór celności co u graczy z pola, porównanie tylko z bramkarzami)
        new("claims_p90", "Przejęte piłki", "/90", GkDistribution, 2, true, s => Per90(s.Claims, s.Minutes), Gk),
        new("sweeper_p90", "Wyjścia z bramki", "/90", GkDistribution, 2, true, s => Per90(s.SweeperActions, s.Minutes), Gk),
        new("gk_pass_accuracy", "Celność podań", "%", GkDistribution, 1, true, s => Pct(s.PassesCompleted, s.PassesAttempted), Gk),
    };

    public static readonly IReadOnlyDictionary<string, MetricDefinition> ByKey =
        All.ToDictionary(m => m.Key);

    ///<summary>
    ///Kolejność grup metryk w profilu - najpierw to, co najważniejsze dla roli na pozycji.
    ///W obrębie grupy kolejność jak w <see cref="All"/>
    ///</summary>
    public static readonly IReadOnlyDictionary<Position, string[]> GroupOrder =
        new Dictionary<Position, string[]>
        {
            [Position.Goalkeeper] = [ShotStopping, GkDistribution],
            [Position.CentreBack] = [Defence, Aerial, OnBall, Creation, Attack],
            [Position.FullBack] = [Defence, Aerial, OnBall, Creation, Attack],
            [Position.DefensiveMidfielder] = [OnBall, Creation, Defence, Attack, Aerial],
            [Position.CentralMidfielder] = [OnBall, Creation, Defence, Attack, Aerial],
            [Position.AttackingMidfielder] = [OnBall, Creation, Defence, Attack, Aerial],
            [Position.Winger] = [Attack, Creation, OnBall, Aerial, Defence],
            [Position.Forward] = [Attack, Creation, OnBall, Aerial, Defence],
        };

    ///<summary>Maksymalna liczba osi na radarze</summary>
    public const int RadarSize = 8;

    ///<summary>
    ///Metryki radaru dobrane do roli na pozycji
    ///Na radar trafia pierwszych <see cref="RadarSize"/> metryk, dla których zawodnik ma wartość
    ///</summary>
    public static readonly IReadOnlyDictionary<Position, string[]> RadarProfiles =
        new Dictionary<Position, string[]>
        {
            [Position.Goalkeeper] = ["save_pct", "goals_prevented_p90", "goals_conceded_p90", "clean_sheet_pct", "claims_p90", "sweeper_p90", "gk_pass_accuracy"],
            [Position.CentreBack] = ["tackles_won_p90", "interceptions_p90", "clearances_p90", "blocks_p90", "aerials_won_p90", "aerial_win_pct", "pass_accuracy", "progressive_passes_p90"],
            [Position.FullBack] = ["tackles_won_p90", "interceptions_p90", "recoveries_p90", "progressive_passes_p90", "progressive_carries_p90", "crosses_p90", "xa_p90", "pass_accuracy"],
            [Position.DefensiveMidfielder] = ["tackles_won_p90", "tackle_success", "interceptions_p90", "recoveries_p90", "pressures_p90", "pass_accuracy", "progressive_passes_p90", "ball_losses_p90"],
            [Position.CentralMidfielder] = ["progressive_passes_p90", "progressive_carries_p90", "passes_into_box_p90", "xa_p90", "pass_accuracy", "recoveries_p90", "tackles_won_p90", "npxg_p90"],
            [Position.AttackingMidfielder] = ["np_goals_p90", "npxg_p90", "xa_p90", "key_passes_p90", "passes_into_box_p90", "dribbles_p90", "progressive_carries_p90", "ball_losses_p90"],
            [Position.Winger] = ["np_goals_p90", "npxg_p90", "xa_p90", "dribbles_p90", "progressive_carries_p90", "crosses_p90", "passes_into_box_p90", "ball_losses_p90"],
            [Position.Forward] = ["np_goals_p90", "npxg_p90", "shots_p90", "shot_accuracy", "xa_p90", "aerials_won_p90", "dribbles_p90", "pressures_p90"],
        };
}