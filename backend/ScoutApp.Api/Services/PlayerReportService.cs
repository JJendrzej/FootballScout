using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Options;
using ScoutApp.Api.Reports;

namespace ScoutApp.Api.Services;

///<summary>raport PDF z danych istniejących serwisów – niczego nie liczy od nowa</summary>
public class PlayerReportService(
    IPlayerService players,
    INoteService notes,
    IMatchHistoryService matches,
    IOptions<ScoutingOptions> options) : IPlayerReportService
{
    public const int RecentMatchesCount = 5;
    public const int MaxNotes = 5;

    public async Task<PlayerReportFile> GeneratePdfAsync(int playerId, CancellationToken ct = default)
    {
        //404 dla nieistniejącego zawodnika rzuca już GetDetailAsync
        var player = await players.GetDetailAsync(playerId, ct);
        var playerNotes = await notes.GetForPlayerAsync(playerId, ct);
        var history = player.Source == DataSource.Import
            ? await matches.GetPlayerMatchesAsync(playerId, ct)
            : [];

        var model = new PlayerReportModel(
            player,
            playerNotes.Take(MaxNotes).ToList(),
            history.Take(RecentMatchesCount).ToList(),
            //dane osobowe jak w profilu: ukryte flagą tylko u zawodników z importu
            options.Value.ShowPersonalData || player.Source == DataSource.Manual,
            DateOnly.FromDateTime(DateTime.Now));

        var pdf = new PlayerReportDocument(model).GeneratePdf();
        return new PlayerReportFile(pdf, FileNameFor(player));
    }

    ///<summary>np. raport-kane-harry.pdf – bez polskich znaków i spacji</summary>
    public static string FileNameFor(PlayerDetailDto p)
    {
        //zamiana ręczna ł, formD jej nie rozkłada
        var name = $"{p.LastName} {p.FirstName}".Trim().ToLowerInvariant().Replace('ł', 'l');
        var sb = new StringBuilder();
        foreach (var ch in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(ch)) sb.Append(ch);
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        var slug = sb.ToString().Trim('-');
        return $"raport-{(slug.Length > 0 ? slug : p.Id.ToString())}.pdf";
    }
}