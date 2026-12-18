namespace ScoutApp.Api.Reports;

///<summary>pojęcie do legendy; puste MetricKeys = pokazywane zawsze</summary>
public sealed record GlossaryEntry(string Term, string Description, params string[] MetricKeys);

///<summary>legenda pojęć w PDF – opisy trzymane zgodnie z etl/build_stats.py i MetricCatalog///</summary>
public static class MetricGlossary
{
    public static readonly IReadOnlyList<GlossaryEntry> All =
    [
        new("/90", "Wartość w przeliczeniu na 90 minut gry (suma z sezonu / minuty × 90)."),
        new("Percentyl", "Jaki odsetek zawodników z tej samej grupy pozycji (z min. liczbą minut) ma gorszy wynik; 80 = lepszy od 80% grupy. Przy metrykach „mniej = lepiej” (np. straty) skala jest odwrócona."),
        new("xG", "Gole oczekiwane - prawdopodobieństwo, że strzał zakończy się golem (model StatsBomb), sumowane dla strzałów.",
            "npxg_p90", "xa_p90", "goals_prevented_p90"),
        new("npxG", "xG bez rzutów karnych – jakość sytuacji wypracowanych z gry.", "npxg_p90"),
        new("xA", "Asysty oczekiwane – suma xG strzałów oddanych przez partnerów bezpośrednio po podaniu zawodnika.", "xa_p90"),
        new("Kluczowe podanie", "Podanie, po którym partner oddał strzał (także asysta).", "key_passes_p90"),
        new("Podanie w pole karne", "Celne podanie z gry zaczęte poza polem karnym rywala i kończące się w nim.", "passes_into_box_p90"),
        new("Podanie progresywne", "Celne podanie z gry, które przybliża piłkę do bramki rywala o co najmniej 25% i nie zaczyna się w defensywnych 40% boiska.",
            "progressive_passes_p90", "progressive_carries_p90"),
        new("Progresywne prowadzenie", "Prowadzenie piłki spełniające regułę podania progresywnego, o długości co najmniej 5 jardów.", "progressive_carries_p90"),
        new("Pressing", "Doskok do rywala z piłką (zdarzenie Pressure w danych StatsBomb).", "pressures_p90"),
        new("Straty piłki", "Odebranie piłki przez rywala lub nieudane przyjęcie.", "ball_losses_p90"),
        new("Gole uratowane (vs xG)", "xG strzałów rywali minus gole stracone po strzałach; > 0 = bramkarz traci mniej, niż wynika z jakości strzałów.", "goals_prevented_p90"),
        new("Czyste konta", "Odsetek meczów rozegranych w całości bez straconego gola.", "clean_sheet_pct"),
        new("Przejęte piłki", "Piłki złapane przez bramkarza (głównie dośrodkowania).", "claims_p90"),
        new("Wyjścia z bramki", "Interwencje bramkarza na przedpolu, poza linią bramkową.", "sweeper_p90"),
    ];

    ///<summary>tylko pojęcia potrzebne do metryk pokazanych w raporcie</summary>
    public static IReadOnlyList<GlossaryEntry> For(IEnumerable<string> metricKeys)
    {
        var keys = metricKeys.ToHashSet();
        return All.Where(e => e.MetricKeys.Length == 0 || e.MetricKeys.Any(keys.Contains)).ToList();
    }
}