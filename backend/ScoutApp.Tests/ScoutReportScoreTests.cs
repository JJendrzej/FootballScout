using ScoutApp.Api.Services;

namespace ScoutApp.Tests;

public class ScoutReportScoreTests
{
    [Fact]
    public void Average_OfAllRatings() =>
        Assert.Equal(3.4, ScoutReportScore.Average(4, 3, 2, 3, 5));

    [Fact]
    public void Average_SkipsMissingRatings() =>
        Assert.Equal(4.5, ScoutReportScore.Average(4, null, 5, null, null));

    [Fact]
    public void Average_IsRoundedToOneDecimal() =>
        Assert.Equal(3.7, ScoutReportScore.Average(4, 4, 3));

    [Fact]
    public void Average_WithoutRatings_ReturnsNull() =>
        Assert.Null(ScoutReportScore.Average(null, null, null, null, null));
}