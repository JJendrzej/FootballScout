namespace ScoutApp.Api.Dtos;

public record MetricValueDto(
    string Key, string Label, string Unit, string Group, int Decimals,
    double? Value, double? Percentile);
