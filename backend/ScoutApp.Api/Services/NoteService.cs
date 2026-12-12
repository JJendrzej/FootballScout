using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Errors;

namespace ScoutApp.Api.Services;

public class NoteService(AppDbContext db) : INoteService
{
    public async Task<IReadOnlyList<NoteDto>> GetForPlayerAsync(int playerId, CancellationToken ct = default)
    {
        await EnsurePlayerExistsAsync(playerId, ct);
        return await db.Notes.AsNoTracking()
            .Where(n => n.PlayerId == playerId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NoteDto(n.Id, n.PlayerId, n.Content, n.Rating, n.CreatedAt, n.UpdatedAt))
            .ToListAsync(ct);
    }

    public async Task<NoteDto> CreateAsync(int playerId, NoteUpsertDto dto, CancellationToken ct = default)
    {
        await EnsurePlayerExistsAsync(playerId, ct);
        var now = DateTime.UtcNow;
        var note = new Note
        {
            PlayerId = playerId,
            Content = dto.Content.Trim(),
            Rating = dto.Rating,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Notes.Add(note);
        await db.SaveChangesAsync(ct);
        return ToDto(note);
    }

    public async Task<NoteDto> UpdateAsync(int id, NoteUpsertDto dto, CancellationToken ct = default)
    {
        var note = await db.Notes.FindAsync([id], ct) ?? throw new NotFoundException("Notatka", id);
        note.Content = dto.Content.Trim();
        note.Rating = dto.Rating;
        note.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return ToDto(note);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var note = await db.Notes.FindAsync([id], ct) ?? throw new NotFoundException("Notatka", id);
        db.Notes.Remove(note);
        await db.SaveChangesAsync(ct);
    }

    private async Task EnsurePlayerExistsAsync(int playerId, CancellationToken ct)
    {
        if (!await db.Players.AnyAsync(p => p.Id == playerId, ct))
            throw new NotFoundException("Zawodnik", playerId);
    }

    private static NoteDto ToDto(Note n) => new(n.Id, n.PlayerId, n.Content, n.Rating, n.CreatedAt, n.UpdatedAt);
}
