using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Services;

namespace ScoutApp.Tests;

public class MetricCatalogTests
{
    private static double? Value(string key, PlayerSeasonStats s) => MetricCatalog.ByKey[key].Selector(s);

    [Theory]
    [InlineData(10.0, 900, 1.0)]
    [InlineData(3.0, 270, 1.0)]
    [InlineData(5.0, 900, 0.5)]
    public void Per90_ScalesToNinetyMinutes(double total, int minutes, double expected) =>
        Assert.Equal(expected, MetricCatalog.Per90(total, minutes)!.Value, precision: 6);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Per90_NoMinutes_ReturnsNull(int minutes) =>
        Assert.Null(MetricCatalog.Per90(10, minutes));

    [Fact]
    public void Per90_NullTotal_ReturnsNull() =>
        Assert.Null(MetricCatalog.Per90(null, 900));

    [Fact]
    public void SavePct_IsSavesDividedByShotsOnTarget()
    {
        var s = new PlayerSeasonStats { Minutes = 900, ShotsOnTargetFaced = 10, Saves = 7 };
        Assert.Equal(70.0, Value("save_pct", s)!.Value, precision: 6);
    }

    [Fact]
    public void SavePct_NoShotsFaced_ReturnsNull() =>
        Assert.Null(Value("save_pct", new PlayerSeasonStats { Minutes = 900 }));

    [Fact]
    public void GoalsPrevented_IsXgMinusGoalsFromShots()
    {
        //40 celnych, 30 obron -> 10 goli po strzałach; xG celnych = 12 -> +2 na 900 min = +0,2 / 90
        var s = new PlayerSeasonStats { Minutes = 900, ShotsOnTargetFaced = 40, Saves = 30, XgOnTargetFaced = 12.0 };
        Assert.Equal(0.2, Value("goals_prevented_p90", s)!.Value, precision: 6);
    }

    [Fact]
    public void PassAccuracy_IsCompletedDividedByAttempted()
    {
        var s = new PlayerSeasonStats { Minutes = 900, PassesAttempted = 100, PassesCompleted = 80 };
        Assert.Equal(80.0, Value("pass_accuracy", s)!.Value, precision: 6);
    }

    [Fact]
    public void PassAccuracy_NoPasses_ReturnsNull() =>
        Assert.Null(Value("pass_accuracy", new PlayerSeasonStats { Minutes = 900 }));

    [Fact]
    public void CleanSheetPct_UsesFullMatches()
    {
        var s = new PlayerSeasonStats { Minutes = 900, FullMatches = 10, CleanSheets = 4 };
        Assert.Equal(40.0, Value("clean_sheet_pct", s)!.Value, precision: 6);
    }

    [Theory]
    [InlineData(MetricScope.All, Position.Goalkeeper, true)]
    [InlineData(MetricScope.All, Position.Forward, true)]
    [InlineData(MetricScope.Outfield, Position.Goalkeeper, false)]
    [InlineData(MetricScope.Outfield, Position.CentreBack, true)]
    [InlineData(MetricScope.Goalkeeper, Position.Goalkeeper, true)]
    [InlineData(MetricScope.Goalkeeper, Position.Winger, false)]
    public void AppliesTo_RespectsScope(MetricScope scope, Position position, bool expected)
    {
        var metric = new MetricDefinition("test", "Test", "/90", "Test", 2, true, _ => 0, scope);
        Assert.Equal(expected, metric.AppliesTo(position));
    }

    [Fact]
    public void Keys_AreUnique() =>
        Assert.Equal(MetricCatalog.All.Count, MetricCatalog.All.Select(m => m.Key).Distinct().Count());

    [Fact]
    public void RadarProfiles_ExistForEveryPosition() =>
        Assert.All(Enum.GetValues<Position>(),
            p => Assert.True(MetricCatalog.RadarProfiles.ContainsKey(p), $"Brak profilu radaru dla {p}"));

    [Fact]
    public void RadarProfiles_UseExistingMetricsMatchingPosition()
    {
        foreach (var (position, keys) in MetricCatalog.RadarProfiles)
        {
            Assert.True(keys.Length <= MetricCatalog.RadarSize, $"Za dużo osi w profilu {position}");
            Assert.Equal(keys.Length, keys.Distinct().Count());
            foreach (var key in keys)
            {
                Assert.True(MetricCatalog.ByKey.ContainsKey(key), $"Nieznana metryka {key} w profilu {position}");
                Assert.True(MetricCatalog.ByKey[key].AppliesTo(position), $"Metryka {key} nie pasuje do pozycji {position}");
            }
        }
    }
}
