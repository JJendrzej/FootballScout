using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Reports;

///<summary>raport PDF: jednostronicowa karta do druku, osobny układ dla zawodnika z bazy i dodanego</summary>
public class PlayerReportDocument(PlayerReportModel model) : IDocument
{
    private const string Muted = "#555555";
    private const string Line = "#bbbbbb";
    private static readonly CultureInfo Pl = CultureInfo.GetCultureInfo("pl-PL");

    //logo StatsBomb (wymóg licencji danych), wczytywane raz; bez pliku stopka ma sam tekst
    private static readonly string LogoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "statsbomb-logo.png");
    private static readonly Lazy<Image?> StatsBombLogo = new(() => File.Exists(LogoPath) ? Image.FromFile(LogoPath) : null);

    private PlayerDetailDto P => model.Player;
    private bool IsManual => P.Source == DataSource.Manual;

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Raport skautingowy – {P.FirstName} {P.LastName}".Trim(),
        Author = "ScoutApp",
        Creator = "ScoutApp",
    };

    public DocumentSettings GetSettings() => DocumentSettings.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(t => t.FontSize(10).LineHeight(1.25f));

            page.Header().Element(ComposeHeader);
            page.Content().PaddingTop(14).Column(col =>
            {
                col.Spacing(16);
                if (IsManual) ComposeManual(col);
                else ComposeImported(col);
                col.Item().Element(ComposeNotes);
                if (!IsManual && P.Stats is not null) col.Item().Element(ComposeGlossary);
            });
            page.Footer().Element(ComposeFooter);
        });
    }

    //nagłówek i stopka
    private void ComposeHeader(IContainer container)
    {
        container.BorderBottom(1).PaddingBottom(6).Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Text($"{P.FirstName} {P.LastName}".Trim()).FontSize(18).Bold();
            });

            var club = P.TeamName ?? P.ClubName;
            var parts = new List<string> { P.DetailedPosition ?? Labels.Positions[P.Position].Label };
            if (club is not null) parts.Add(club);
            if (P.Nationality is not null) parts.Add(P.Nationality);
            if (model.ShowPersonalData)
            {
                if (P.BirthDate is { } b) parts.Add($"ur. {b:dd.MM.yyyy}");
                if (P.HeightCm is { } h) parts.Add($"{h} cm");
                if (P.Foot is { } f) parts.Add($"noga: {Labels.Feet[f].ToLower(Pl)}");
                if (P.MarketValueEur is { } v) parts.Add($"wartość: {v.ToString("N0", Pl)} €");
            }
            col.Item().Text(string.Join(" · ", parts)).FontColor(Muted);
        });
    }

    private void ComposeFooter(IContainer container)
    {
        container.BorderTop(0.5f).BorderColor(Line).PaddingTop(5).Row(row =>
        {
            row.RelativeItem().AlignMiddle().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(7.5f).FontColor(Muted));
                t.Span($"ScoutApp, {model.GeneratedOn:dd.MM.yyyy} · strona ");
                t.CurrentPageNumber();
                t.Span(" z ");
                t.TotalPages();
            });

            if (IsManual) return;
            row.AutoItem().AlignMiddle().PaddingRight(6)
                .Text("Dane: StatsBomb Open Data, Premier League 2015/16").FontSize(7.5f).FontColor(Muted);
            if (StatsBombLogo.Value is { } logo)
                row.ConstantItem(75).AlignMiddle().Height(12).Image(logo).FitArea();
        });
    }

    //zawodnik z bazy
    private void ComposeImported(ColumnDescriptor col)
    {
        if (P.Stats is not { } s)
        {
            col.Item().Text("Brak statystyk z bieżącego sezonu.").FontColor(Muted);
            return;
        }

        col.Item().Text(SeasonLine(s)).SemiBold();

        var group = Labels.Positions[P.Position].Label.ToLower(Pl);
        col.Item().Element(c => Section(c, "W skrócie", body => body.Column(c2 =>
        {
            if (s.BelowMinimumMinutes)
            {
                c2.Item().Text($"Zawodnik rozegrał tylko {s.Minutes} min (próg porównań: {s.MinMinutes}), więc mocnych " +
                               "i słabych stron nie wskazujemy – wartości /90 i percentyle przy tak małej próbie są mało wiarygodne.");
                return;
            }
            c2.Item().Text($"Na tle {s.ComparisonGroupSize} zawodników z grupy „{group}” (min. {s.MinMinutes} minut).")
                .FontSize(9).FontColor(Muted);
            c2.Item().PaddingTop(6).Row(row =>
            {
                row.Spacing(20);
                row.RelativeItem().Element(c3 => SummaryList(c3, "Mocne strony",
                    ScoutingSummary.Strengths(s.Metrics), "brak metryk powyżej 66. percentyla"));
                row.RelativeItem().Element(c3 => SummaryList(c3, "Słabsze strony",
                    ScoutingSummary.Weaknesses(s.Metrics), "brak metryk poniżej 33. percentyla"));
            });
        })));

        col.Item().Element(c => Section(c, "Kluczowe metryki dla pozycji", body => ComposeKeyMetrics(body, s)));

        if (model.RecentMatches.Count > 0)
            col.Item().Element(c => Section(c, "Forma - ostatnie mecze", ComposeForm));
    }

    private string SeasonLine(SeasonStatsDto s)
    {
        var parts = new List<string>
        {
            $"Sezon {s.Season} · mecze: {s.Matches}",
            $"{s.Minutes.ToString("N0", Pl)} min",
        };
        if (P.Position == Position.Goalkeeper)
        {
            parts.Add($"czyste konta: {s.CleanSheets}");
            parts.Add($"stracone gole: {s.GoalsConceded}");
        }
        else
        {
            parts.Add($"gole: {s.Goals}");
            parts.Add($"asysty: {s.Assists}");
        }
        parts.Add($"kartki: {s.YellowCards} ż., {s.RedCards} cz.");
        return string.Join(" · ", parts);
    }

    private static void SummaryList(IContainer container, string title, IReadOnlyList<MetricValueDto> metrics, string empty)
    {
        container.Column(col =>
        {
            col.Item().Text(title).Bold();
            if (metrics.Count == 0)
                col.Item().Text(empty).FontColor(Muted);
            foreach (var m in metrics)
                col.Item().Text(t =>
                {
                    t.Span("• " + m.Label + " ");
                    t.Span($"{FormatValue(m)} – {FormatNumber(m.Percentile, 0)}. percentyl").FontColor(Muted);
                });
        });
    }

    private void ComposeKeyMetrics(IContainer container, SeasonStatsDto s)
    {
        var byKey = s.Metrics.ToDictionary(m => m.Key);
        var keyMetrics = P.RadarKeys.Where(byKey.ContainsKey).Select(k => byKey[k]).ToList();

        container.Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.RelativeColumn(4);
                c.RelativeColumn(2);
                c.RelativeColumn(2);
                c.RelativeColumn(2);
            });
            table.Header(h =>
            {
                foreach (var title in new[] { "Metryka", "Grupa", "Wartość", "Percentyl" })
                    h.Cell().BorderBottom(0.75f).PaddingBottom(3)
                        .Element(c => title is "Wartość" or "Percentyl" ? c.AlignRight() : c)
                        .Text(title).FontSize(8.5f).Bold().FontColor(Muted);
            });
            foreach (var m in keyMetrics)
            {
                table.Cell().Element(Cell).Text(m.Label);
                table.Cell().Element(Cell).Text(m.Group).FontColor(Muted);
                table.Cell().Element(Cell).AlignRight().Text(FormatValue(m));
                table.Cell().Element(Cell).AlignRight().Text(FormatNumber(m.Percentile, 0)).SemiBold();
            }
        });
    }

    private void ComposeForm(IContainer container)
    {
        var matches = model.RecentMatches;
        container.Column(col =>
        {
            foreach (var m in matches)
            {
                var result = m.Result switch { MatchResult.Win => "Z", MatchResult.Draw => "R", _ => "P" };
                var extras = new List<string>();
                if (m.Goals > 0) extras.Add($"gole: {m.Goals}");
                if (m.Assists > 0) extras.Add($"asysty: {m.Assists}");
                if (m.YellowCards > 0) extras.Add("żółta kartka");
                if (m.RedCards > 0) extras.Add("czerwona kartka");

                col.Item().Row(row =>
                {
                    row.ConstantItem(62).Text($"{m.Date:dd.MM.yyyy}").FontColor(Muted);
                    row.ConstantItem(14).Text(result).Bold();
                    row.ConstantItem(30).Text($"{m.TeamScore}:{m.OpponentScore}");
                    row.RelativeItem().Text($"{(m.IsHome ? "dom" : "wyjazd")} – {m.OpponentName}");
                    row.ConstantItem(90).Text(m.Started ? $"{m.Minutes} min" : $"{m.Minutes} min (z ławki)").FontColor(Muted);
                    row.ConstantItem(110).AlignRight().Text(string.Join(", ", extras));
                });
            }
        });
    }

    //dodany zawodnik
    private void ComposeManual(ColumnDescriptor col)
    {
        if (P.Report is not { } r)
        {
            col.Item().Text("Skaut nie uzupełnił jeszcze raportu z obserwacji.").FontColor(Muted);
            return;
        }

        col.Item().Text(t =>
        {
            t.Span("Obserwacja: ").SemiBold();
            t.Span(r.ObservedMatch ?? "—");
            if (r.ObservedOn is { } d) t.Span($", {d:dd.MM.yyyy}");
            if (P.CreatedByName is { } author) t.Span($" · skaut: {author}");
        });

        var ratings = new List<(string Label, int? Value)>
        {
            ("Technika", r.Technique), ("Szybkość", r.Speed), ("Fizyczność", r.Physical),
            ("Podejmowanie decyzji", r.DecisionMaking), ("Potencjał", r.Potential),
        };
        var average = ScoutReportScore.Average(ratings.Select(x => x.Value).ToArray());

        col.Item().Element(c => Section(c, "Oceny (skala 1–5)", body => body.Width(260).Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.RelativeColumn(3);
                cd.RelativeColumn(1);
            });
            foreach (var (label, value) in ratings)
            {
                table.Cell().Element(Cell).Text(label);
                table.Cell().Element(Cell).AlignRight().Text(value is null ? "—" : $"{value}/5");
            }
            table.Cell().PaddingTop(4).Text("Średnia").Bold();
            table.Cell().PaddingTop(4).AlignRight().Text(average is null ? "—" : $"{FormatNumber(average, 1)}/5").Bold();
        })));

        col.Item().Element(c => Section(c, "Mocne strony", body => Paragraph(body, r.Strengths)));
        col.Item().Element(c => Section(c, "Słabe strony", body => Paragraph(body, r.Weaknesses)));
        col.Item().Element(c => Section(c, "Podsumowanie", body => Paragraph(body, r.Summary)));
    }

    //wspólne
    private void ComposeNotes(IContainer container)
    {
        Section(container, "Notatki skauta", body => body.Column(col =>
        {
            if (model.Notes.Count == 0)
                col.Item().Text("Brak notatek.").FontColor(Muted);
            foreach (var n in model.Notes)
            {
                col.Item().PaddingBottom(5).Text(t =>
                {
                    t.Span(n.CreatedAt.ToString("dd.MM.yyyy")).FontColor(Muted);
                    if (n.AuthorName is { } author) t.Span($", {author}").FontColor(Muted); 
                    if (n.Rating is { } rating) t.Span($" (ocena {rating}/10)").FontColor(Muted);
                    t.Span(" – " + n.Content);
                });
            }
        }));
    }

    private void ComposeGlossary(IContainer container)
    {
        var s = P.Stats!;
        var shown = P.RadarKeys
            .Concat(ScoutingSummary.Strengths(s.Metrics).Select(m => m.Key))
            .Concat(ScoutingSummary.Weaknesses(s.Metrics).Select(m => m.Key));

        container.BorderTop(0.5f).BorderColor(Line).PaddingTop(6).Column(col =>
        {
            foreach (var e in MetricGlossary.For(shown))
                col.Item().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontSize(7.5f).FontColor(Muted));
                    t.Span(e.Term + ": ").Bold();
                    t.Span(e.Description);
                });
        });
    }

    ///<summary>wspólny nagłówek sekcji raportu</summary>
    private static void Section(IContainer container, string title, Action<IContainer> body)
    {
        container.Column(col =>
        {
            col.Item().BorderBottom(0.5f).BorderColor(Line).PaddingBottom(2)
                .Text(title.ToUpper(Pl)).FontSize(9).Bold().LetterSpacing(0.04f);
            body(col.Item().PaddingTop(6));
        });
    }

    private static void Paragraph(IContainer container, string? text) =>
        container.Text(string.IsNullOrWhiteSpace(text) ? "—" : text);

    private static IContainer Cell(IContainer c) => c.BorderBottom(0.5f).BorderColor(Line).PaddingVertical(3);

    private static string FormatValue(MetricValueDto m) =>
        m.Value is null ? "—" : $"{FormatNumber(m.Value, m.Decimals)} {m.Unit}";

    private static string FormatNumber(double? value, int decimals) =>
        value is null ? "—" : value.Value.ToString("N" + decimals, Pl);
}
