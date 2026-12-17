using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Tests;

public class DetailedPositionsTests
{
    [Fact]
    public void LabelsAndShortcuts_AreUnique()
    {
        Assert.Equal(DetailedPositions.All.Count, DetailedPositions.All.Select(p => p.Label).Distinct().Count());
        Assert.Equal(DetailedPositions.All.Count, DetailedPositions.All.Select(p => p.Short).Distinct().Count());
    }

    [Fact]
    public void EveryPositionGroup_HasDetailedPositions()
    {
        foreach (var group in Enum.GetValues<Position>())
            Assert.Contains(DetailedPositions.All, p => p.Group == group);
    }
}
