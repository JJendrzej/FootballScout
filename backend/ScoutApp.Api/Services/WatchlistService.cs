using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Errors;

namespace ScoutApp.Api.Services;

public class WatchlistService(AppDbContext db) : IWatchlistService
{
    public async Task AddAsync(int playerId, CancellationToken ct = default)
    {
        if (!await db.Players.AnyAsync(p => p.Id == playerId, ct))
            throw new NotFoundException("Zawodnik", playerId);

        if (await db.WatchlistEntries.AnyAsync(w => w.PlayerId == playerId, ct))
            return;

        db.WatchlistEntries.Add(new WatchlistEntry { PlayerId = playerId, AddedAt = DateTime.UtcNow });
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveAsync(int playerId, CancellationToken ct = default)
    {
        var entry = await db.WatchlistEntries.FirstOrDefaultAsync(w => w.PlayerId == playerId, ct);
        if (entry is null) return;

        db.WatchlistEntries.Remove(entry);
        await db.SaveChangesAsync(ct);
    }
}
