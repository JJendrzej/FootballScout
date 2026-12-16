using Microsoft.Extensions.Options;
using ScoutApp.Api.Domain;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Options;

namespace ScoutApp.Api.Services;

public class MetaService(IOptions<ScoutingOptions> options) : IMetaService
{
    public MetaDto GetMeta()
    {
        var opt = options.Value;
        return new MetaDto(
            opt.CurrentSeason,
            opt.MinMinutesForPercentiles,
            opt.ShowPersonalData,
            Enum.GetValues<Position>()
                .Select(p => new PositionOptionDto(p, Labels.Positions[p].Label, Labels.Positions[p].Short))
                .ToList(),
            DetailedPositions.All                                              
                .Select(d => new DetailedPositionOptionDto(d.Label, d.Short, d.Group))
                .ToList(),
            Enum.GetValues<PreferredFoot>()
                .Select(f => new FootOptionDto(f, Labels.Feet[f]))
                .ToList(),
            MetricCatalog.All
                .Select(m => new MetricInfoDto(m.Key, m.Label, m.Unit, m.Group, m.Decimals, m.HigherIsBetter, m.Scope.ToString()))
                .ToList());
    }
}
