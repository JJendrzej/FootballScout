using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Services;
using static ScoutApp.Tests.TestData.Builders;

namespace ScoutApp.Tests;

public class PlayerProfileBuilderTests
{
    private const int MinMinutes = 450;

    [Fact]
    public void OutfieldPlayer_HasNoGoalkeeperMetrics()
    {
        var stats = NewStats(900, goals: 5);
        var dto = PlayerProfileBuilder.BuildSeasonStats(stats, [stats], MinMinutes, Position.Forward);

        Assert.Contains(dto.Metrics, m => m.Key == "np_goals_p90");
        Assert.DoesNotContain(dto.Metrics, m => m.Key == "save_pct");
    }

    [Fact]
    public void Goalkeeper_HasGoalkeeperMetricsOnly()
    {
        var stats = NewStats(900);
        stats.ShotsOnTargetFaced = 10;
        stats.Saves = 7;
        var dto = PlayerProfileBuilder.BuildSeasonStats(stats, [stats], MinMinutes, Position.Goalkeeper);

        var savePct = Assert.Single(dto.Metrics, m => m.Key == "save_pct");
        Assert.Equal(70.0, savePct.Value!.Value, precision: 6);
        Assert.DoesNotContain(dto.Metrics, m => m.Key == "np_goals_p90");
    }

    [Fact]
    public void Percentile_IsComputedAgainstPeers()
    {
        var player = NewStats(900, goals: 10);   //1,0 / 90
        var peers = new[] { NewStats(900, goals: 0), NewStats(900, goals: 5), player };

        var dto = PlayerProfileBuilder.BuildSeasonStats(player, peers, MinMinutes, Position.Forward);

        //2 mniejsze + 0,5 × 1 równa = 2,5 z 3 -> 83,3
        var goals = Assert.Single(dto.Metrics, m => m.Key == "np_goals_p90");
        Assert.Equal(83.3, goals.Percentile!.Value, precision: 6);
        Assert.Equal(3, dto.ComparisonGroupSize);
    }

    [Fact]
    public void BelowMinimumMinutes_IsFlagged()
    {
        var dto = PlayerProfileBuilder.BuildSeasonStats(NewStats(300), [], MinMinutes, Position.Forward);
        Assert.True(dto.BelowMinimumMinutes);
        Assert.Equal(MinMinutes, dto.MinMinutes);
    }

    [Fact]
    public void MetricWithoutDataAnywhere_IsHidden()
    {
        //brak podań i pusta grupa porównawcza -> celność podań nie ma sensu
        var dto = PlayerProfileBuilder.BuildSeasonStats(NewStats(900), [], MinMinutes, Position.Forward);
        Assert.DoesNotContain(dto.Metrics, m => m.Key == "pass_accuracy");
    }

    [Fact]
    public void RadarKeys_NoStats_IsEmpty() =>
        Assert.Empty(PlayerProfileBuilder.RadarKeys(Position.Forward, null));

    [Fact]
    public void RadarKeys_SkipMetricsWithoutValue()
    {
        var stats = NewStats(900, goals: 5);   //PassesAttempted = 0 -> pass_accuracy = null
        var dto = PlayerProfileBuilder.BuildSeasonStats(stats, [stats], MinMinutes, Position.Forward);

        var keys = PlayerProfileBuilder.RadarKeys(Position.Forward, dto);

        Assert.DoesNotContain("pass_accuracy", keys);
        Assert.Equal(7, keys.Count);
    }
}
