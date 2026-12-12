using Microsoft.AspNetCore.Mvc;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api/players")]
public class PlayersController(IPlayerService players) : ControllerBase
{
    ///<summary>Lista zawodników z wyszukiwaniem, filtrami, sortowaniem i stronicowaniem</summary>
    [HttpGet]
    public Task<PagedResult<PlayerListItemDto>> List([FromQuery] PlayerQuery query, CancellationToken ct) =>
        players.GetListAsync(query, ct);

    ///<summary>Profil zawodnika ze statystykami sezonu i percentylami w obrębie pozycji</summary>
    [HttpGet("{id:int}")]
    public Task<PlayerDetailDto> Get(int id, CancellationToken ct) =>
        players.GetDetailAsync(id, ct);

    ///<summary>Dodanie zawodnika ręcznie (source = Manual)</summary>
    [HttpPost]
    public async Task<IActionResult> Create(PlayerUpsertDto dto, CancellationToken ct)
    {
        var id = await players.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    ///<summary>Edycja. U zawodnika z importu zmieniają się tylko pola skauta</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PlayerUpsertDto dto, CancellationToken ct)
    {
        await players.UpdateAsync(id, dto, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await players.DeleteAsync(id, ct);
        return NoContent();
    }
}