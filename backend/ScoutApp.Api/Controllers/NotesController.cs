using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain;
using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api")]
public class NotesController(AppDbContext db) : ControllerBase
{
    [HttpGet("players/{playerId:int}/notes")]
    public async Task<ActionResult<List<NoteDto>>> List(int playerId, CancellationToken ct)
    {
        if (!await db.Players.AnyAsync(p => p.Id == playerId, ct)) return NotFound();
        return await db.Notes.AsNoTracking()
            .Where(n => n.PlayerId == playerId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NoteDto(n.Id, n.PlayerId, n.Content, n.Rating, n.CreatedAt, n.UpdatedAt))
            .ToListAsync(ct);
    }

    [HttpPost("players/{playerId:int}/notes")]
    public async Task<ActionResult<NoteDto>> Create(int playerId, NoteUpsertDto dto, CancellationToken ct)
    {
        if (!await db.Players.AnyAsync(p => p.Id == playerId, ct)) return NotFound();
        var now = DateTime.UtcNow;
        var note = new Note
        {
            PlayerId = playerId, Content = dto.Content.Trim(), Rating = dto.Rating,
            CreatedAt = now, UpdatedAt = now,
        };
        db.Notes.Add(note);
        await db.SaveChangesAsync(ct);
        return ToDto(note);
    }

    [HttpPut("notes/{id:int}")]
    public async Task<ActionResult<NoteDto>> Update(int id, NoteUpsertDto dto, CancellationToken ct)
    {
        var note = await db.Notes.FindAsync([id], ct);
        if (note is null) return NotFound();
        note.Content = dto.Content.Trim();
        note.Rating = dto.Rating;
        note.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return ToDto(note);
    }

    [HttpDelete("notes/{id:int}")]
    public async Task<ActionResult> Delete(int id, CancellationToken ct)
    {
        var note = await db.Notes.FindAsync([id], ct);
        if (note is null) return NotFound();
        db.Notes.Remove(note);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static NoteDto ToDto(Note n) => new(n.Id, n.PlayerId, n.Content, n.Rating, n.CreatedAt, n.UpdatedAt);
}
