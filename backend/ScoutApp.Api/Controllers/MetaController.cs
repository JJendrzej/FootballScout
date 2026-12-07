using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api")]
public class MetaController(AppDbContext db, IOptions<ScoutingOptions> options) : ControllerBase
{
    [HttpGet("teams")]
    public async Task<ActionResult<List<TeamDto>>> Teams(CancellationToken ct) =>
        await db.Teams.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TeamDto(t.Id, t.Name, t.ShortName))
            .ToListAsync(ct);

    ///<summary>Słowniki dla frontendu: pozycje, katalog metryk, ustawienia sezonu</summary>
    [HttpGet("meta")]
    public IActionResult Meta() => Ok(new
    {
        currentSeason = options.Value.CurrentSeason,
        minMinutesForPercentiles = options.Value.MinMinutesForPercentiles,
        positions = Enum.GetValues<Position>()
            .Select(p => new { value = p, label = Labels.Positions[p].Label, @short = Labels.Positions[p].Short }),
        feet = Enum.GetValues<PreferredFoot>()
            .Select(f => new { value = f, label = Labels.Feet[f] }),
        metrics = MetricCatalog.All
            .Select(m => new { m.Key, m.Label, m.Unit, m.Group, m.Decimals, m.HigherIsBetter, scope = m.Scope.ToString() }),
    });
}
