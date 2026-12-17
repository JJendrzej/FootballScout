using Microsoft.AspNetCore.Mvc;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api/players/{playerId:int}/matches")]
public class PlayerMatchesController(IMatchHistoryService matches) : ControllerBase
{
    ///<summary>historia meczów zawodnika od najnowszego ze statystykami z każdego meczu</summary>
    [HttpGet]
    public Task<IReadOnlyList<PlayerMatchDto>> List(int playerId, CancellationToken ct) =>
        matches.GetPlayerMatchesAsync(playerId, ct);
}
