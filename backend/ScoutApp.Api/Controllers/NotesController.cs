using Microsoft.AspNetCore.Mvc;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api")]
public class NotesController(INoteService notes) : ControllerBase
{
    [HttpGet("players/{playerId:int}/notes")]
    public Task<IReadOnlyList<NoteDto>> List(int playerId, CancellationToken ct) =>
        notes.GetForPlayerAsync(playerId, ct);

    [HttpPost("players/{playerId:int}/notes")]
    public Task<NoteDto> Create(int playerId, NoteUpsertDto dto, CancellationToken ct) =>
        notes.CreateAsync(playerId, dto, ct);

    [HttpPut("notes/{id:int}")]
    public Task<NoteDto> Update(int id, NoteUpsertDto dto, CancellationToken ct) =>
        notes.UpdateAsync(id, dto, ct);

    [HttpDelete("notes/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await notes.DeleteAsync(id, ct);
        return NoContent();
    }
}
