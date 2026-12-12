namespace ScoutApp.Api.Dtos;

public record SeasonStatsDto(
    string Season, string Competition, int Matches, int Minutes, int Goals, int Assists,
    int CleanSheets, int GoalsConceded,
    bool BelowMinimumMinutes, int ComparisonGroupSize, int MinMinutes,
    IReadOnlyList<MetricValueDto> Metrics);
