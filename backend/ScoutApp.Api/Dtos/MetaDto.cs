namespace ScoutApp.Api.Dtos
{
    /// <summary>
    /// Słowniki dla frontednu: ustawienia sezonu, pozycje, lepsza noga, katalog metryk
    /// </summary>
    /// 
    public record MetaDto(
        string CurrentSeason, int MinMinutesForPercentiles, bool ShowPersonalData,
        IReadOnlyList<PositionOptionDto> Positions,
        IReadOnlyList<FootOptionDto> Feet,
        IReadOnlyList<MetricInfoDto> Metrics);

}
