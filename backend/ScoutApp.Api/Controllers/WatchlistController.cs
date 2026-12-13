using Microsoft.AspNetCore.Mvc;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api/players/{playerId:int}/watchlist")]
public class WatchlistController(IWatchlistService watchlist) : ControllerBase
{
    [HttpPut]
    public async Task<IActionResult> Watch(int playerId, CancellationToken ct)
    {
        await watchlist.AddAsync(playerId, ct);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> Unwatch(int playerId, CancellationToken ct)
    {
        await watchlist.RemoveAsync(playerId, ct);
        return NoContent();
    }
}
