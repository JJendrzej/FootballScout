namespace ScoutApp.Api.Dtos
{
    /// <summary>
    /// Słowniki dla frontednu: ustawienia sezonu, pozycje, lepsza noga, katalog metryk
    /// </summary>
    /// 
    public record MetaDto(
        string CurrentSeason, int MinMinutesForPercentiles,
        IReadOnlyList<PositionOptionDto> Positions,
        IReadOnlyList<FootOptionDto> Feet,
        IReadOnlyList<MetricInfoDto> Metrics);

}
