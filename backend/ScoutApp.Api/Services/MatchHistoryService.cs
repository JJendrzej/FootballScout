using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Errors;

namespace ScoutApp.Api.Services;

public class MatchHistoryService(AppDbContext db) : IMatchHistoryService
{
    public async Task<IReadOnlyList<PlayerMatchDto>> GetPlayerMatchesAsync(int playerId, CancellationToken ct = default)
    {
        //grupa pozycji zawodnika decyduje o tym, które statystyki pokazać (jak radar w profilu)
        var position = await db.Players
            .Where(p => p.Id == playerId)
            .Select(p => (Position?)p.Position)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Zawodnik", playerId);

        var rows = await db.PlayerMatchStats
            .AsNoTracking()
            .Where(s => s.PlayerId == playerId)
            .Include(s => s.Match).ThenInclude(m => m.HomeTeam)
            .Include(s => s.Match).ThenInclude(m => m.AwayTeam)
            .OrderByDescending(s => s.Match.MatchDate).ThenByDescending(s => s.MatchId)
            .ToListAsync(ct);

        var highlights = MatchStatCatalog.HighlightsFor(position);
        var details = MatchStatCatalog.DetailsFor(position);
        return rows.Select(s => ToDto(s, highlights, details)).ToList();
    }

    public static PlayerMatchDto ToDto(
        PlayerMatchStats s, IReadOnlyList<MatchStatDefinition> highlights, IReadOnlyList<MatchStatDefinition> details)
    {
        var m = s.Match;
        var view = MatchPerspective.For(m, s.TeamId);
        var (team, opponent) = view.IsHome ? (m.HomeTeam, m.AwayTeam) : (m.AwayTeam, m.HomeTeam);

        return new PlayerMatchDto(
            m.Id, m.MatchDate, m.MatchWeek,
            team.Name, opponent.Name, view.IsHome,
            view.TeamScore, view.OpponentScore, view.Result,
            s.Minutes, s.Started, s.Position,
            s.Goals, s.Assists, s.YellowCards, s.RedCards, s.CleanSheets > 0,
            highlights.Select(d => ToStat(d, s)).ToList(),
            details.Select(d => ToStat(d, s)).ToList());
    }

    private static MatchStatDto ToStat(MatchStatDefinition d, PlayerMatchStats s)
    {
        var value = d.Value(s);
        return new MatchStatDto(d.Key, d.Label, d.Short, d.Group,
            value is null ? null : Math.Round(value.Value, d.Decimals), d.Decimals, d.Unit);
    }
}
