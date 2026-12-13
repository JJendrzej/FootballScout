using ScoutApp.Api.Services;

namespace ScoutApp.Tests;

public class StatisticsTests
{
    [Fact]
    public void PercentileRank_EmptyPopulation_ReturnsNull() =>
        Assert.Null(Statistics.PercentileRank([], 5));

    [Theory]
    [InlineData(4.0, 87.5)]   // 3 mniejsze + 0,5 × 1 równa = 3,5 z 4
    [InlineData(1.0, 12.5)]   // 0 mniejszych + 0,5
    [InlineData(2.5, 50.0)]   // wartość spoza populacji: 2 mniejsze z 4
    [InlineData(10.0, 100.0)]
    [InlineData(0.0, 0.0)]
    public void PercentileRank_HigherIsBetter(double value, double expected)
    {
        double[] population = [1, 2, 3, 4];
        Assert.Equal(expected, Statistics.PercentileRank(population, value)!.Value, precision: 6);
    }

    [Fact]
    public void PercentileRank_TiesCountedAsHalf() =>
        Assert.Equal(50.0, Statistics.PercentileRank([7, 7, 7, 7], 7)!.Value, precision: 6);

    [Fact]
    public void PercentileRank_LowerIsBetter_IsInverted() =>
        Assert.Equal(87.5, Statistics.PercentileRank([1, 2, 3, 4], 1, higherIsBetter: false)!.Value, precision: 6);
}
