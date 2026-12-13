using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Services;

public sealed record MetricDefinition(
    string Key,
    string Label,
    string Unit,
    string Group,
    int Decimals,
    bool HigherIsBetter,
    Func<PlayerSeasonStats, double?> Selector,
    MetricScope Scope = MetricScope.All)
{
    public bool AppliesTo(Position position) => Scope switch
    {
        MetricScope.Outfield => position != Position.Goalkeeper,
        MetricScope.Goalkeeper => position == Position.Goalkeeper,
        _ => true,
    };
}
