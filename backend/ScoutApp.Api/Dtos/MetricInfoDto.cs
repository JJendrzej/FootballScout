namespace ScoutApp.Api.Dtos;

/// <summary>
/// Opis metryki dla frontendu (bez funkcji liczacej)
/// </summary>
/// <param name="Key"></param>
/// <param name="Label"></param>
/// <param name="Unit"></param>
/// <param name="Group"></param>
/// <param name="Decimals"></param>
/// <param name="HigherIsBetter"></param>
/// <param name="Scope"></param>
public record MetricInfoDto(string Key, string Label, string Unit, string Group, int Decimals,
    bool HigherIsBetter, string Scope);

