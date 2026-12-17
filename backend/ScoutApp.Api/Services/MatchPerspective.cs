using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Services;

///<summary>mecz widziany z perspektywy jednej drużyny: dom/wyjazd, rywal, bramki i rezultat</summary>
public sealed record MatchPerspective(bool IsHome, int TeamScore, int OpponentScore, MatchResult Result)
{
    public static MatchPerspective For(Match match, int teamId)
    {
        var isHome = match.HomeTeamId == teamId;
        if (!isHome && match.AwayTeamId != teamId)
            throw new ArgumentException($"Drużyna {teamId} nie grała w meczu {match.Id}.", nameof(teamId));

        var (team, opponent) = isHome ? (match.HomeScore, match.AwayScore) : (match.AwayScore, match.HomeScore);
        var result = team > opponent ? MatchResult.Win : team < opponent ? MatchResult.Loss : MatchResult.Draw;
        return new MatchPerspective(isHome, team, opponent, result);
    }
}
