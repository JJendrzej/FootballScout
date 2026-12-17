using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Services;

namespace ScoutApp.Tests;

public class MatchPerspectiveTests
{
    private static Match Game(int homeScore, int awayScore) =>
        new() { Id = 1, HomeTeamId = 10, AwayTeamId = 20, HomeScore = homeScore, AwayScore = awayScore };

    [Fact]
    public void HomeTeam_Win()
    {
        var view = MatchPerspective.For(Game(2, 0), teamId: 10);
        Assert.True(view.IsHome);
        Assert.Equal((2, 0, MatchResult.Win), (view.TeamScore, view.OpponentScore, view.Result));
    }

    [Fact]
    public void AwayTeam_SeesScoreFromOwnSide()
    {
        var view = MatchPerspective.For(Game(2, 0), teamId: 20);
        Assert.False(view.IsHome);
        Assert.Equal((0, 2, MatchResult.Loss), (view.TeamScore, view.OpponentScore, view.Result));
    }

    [Fact]
    public void EqualScore_IsDraw() =>
        Assert.Equal(MatchResult.Draw, MatchPerspective.For(Game(1, 1), teamId: 20).Result);

    [Fact]
    public void TeamNotInMatch_Throws() =>
        Assert.Throws<ArgumentException>(() => MatchPerspective.For(Game(1, 0), teamId: 99));
}

public class MatchStatCatalogTests
{
    [Fact]
    public void EveryPosition_HasHighlights_WithKnownKeys()
    {
        foreach (var position in Enum.GetValues<Position>())
        {
            Assert.True(MatchStatCatalog.Highlights.ContainsKey(position), $"Brak statystyk w wierszu dla {position}");
            Assert.All(MatchStatCatalog.Highlights[position], k => Assert.True(MatchStatCatalog.ByKey.ContainsKey(k), k));
        }
    }

    [Fact]
    public void Goalkeeper_Details_OnlyGoalkeeperGroups()
    {
        var groups = MatchStatCatalog.DetailsFor(Position.Goalkeeper).Select(d => d.Group).Distinct();
        Assert.Equal([MetricCatalog.ShotStopping, MetricCatalog.GkDistribution], groups);
    }

    [Fact]
    public void Forward_Details_StartWithAttack_AndSkipGoalkeeperStats()
    {
        var details = MatchStatCatalog.DetailsFor(Position.Forward);
        Assert.Equal(MetricCatalog.Attack, details[0].Group);
        Assert.DoesNotContain(details, d => d.Key == "saves");
    }

    [Fact]
    public void PassAccuracy_WithoutPasses_IsNull()
    {
        var stat = MatchStatCatalog.ByKey["pass_accuracy"];
        Assert.Null(stat.Value(new PlayerMatchStats()));
        Assert.Equal(75, stat.Value(new PlayerMatchStats { PassesAttempted = 20, PassesCompleted = 15 }));
    }

    [Fact]
    public void CombinedHighlight_SumsBothStats() =>
        Assert.Equal(5, MatchStatCatalog.ByKey["tackles_interceptions"].Value(
            new PlayerMatchStats { TacklesWon = 2, Interceptions = 3 }));
}
