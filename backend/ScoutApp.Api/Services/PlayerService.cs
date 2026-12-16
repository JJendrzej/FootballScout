using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Errors;
using ScoutApp.Api.Options;

namespace ScoutApp.Api.Services;

public class PlayerService(AppDbContext db, IOptions<ScoutingOptions> options) : IPlayerService
{
    private readonly ScoutingOptions _opt = options.Value;

    public async Task<PagedResult<PlayerListItemDto>> GetListAsync(PlayerQuery q, CancellationToken ct = default)
    {
        var season = _opt.CurrentSeason;
        var query = db.Players.AsNoTracking().ApplyFilters(q, season);

        var total = await query.CountAsync(ct);
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 100);
        var desc = string.Equals(q.Dir, "desc", StringComparison.OrdinalIgnoreCase);

        var rows = await query
            .ApplySort(q.Sort, desc, season)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(p => new
            {
                p.Id,
                p.FirstName,
                p.LastName,
                p.Position,
                p.TeamId,
                TeamName = p.Team != null ? p.Team.Name : null,
                p.Nationality,
                p.Source,
                IsWatched = p.WatchlistEntry != null,
                Stats = p.SeasonStats
                    .Where(s => s.Season == season)
                    .Select(s => new { s.Matches, s.Minutes, s.Goals, s.Assists })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        var items = rows.Select(r => new PlayerListItemDto(
            r.Id, r.FirstName, r.LastName, r.Position, r.TeamId, r.TeamName,
            r.Nationality, r.Source, r.IsWatched,
            r.Stats?.Matches, r.Stats?.Minutes, r.Stats?.Goals, r.Stats?.Assists
        )).ToList();

        return new PagedResult<PlayerListItemDto>(items, total, page, size);
    }

    public async Task<PlayerDetailDto> GetDetailAsync(int id, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking()
                    .Include(x => x.Team)
                    .Include(x => x.WatchlistEntry)
                    .Include(x => x.SeasonStats)
                    .FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException("Zawodnik", id);

        var stats = p.SeasonStats.FirstOrDefault(s => s.Season == _opt.CurrentSeason)
                    ?? p.SeasonStats.OrderByDescending(s => s.Season).FirstOrDefault();

        SeasonStatsDto? statsDto = null;
        if (stats is not null)
        {
            var peers = await GetComparisonGroupAsync(stats, p.Position, ct);
            statsDto = PlayerProfileBuilder.BuildSeasonStats(stats, peers, _opt.MinMinutesForPercentiles, p.Position);
        }

        return new PlayerDetailDto(
            p.Id, p.FirstName, p.LastName, p.Position, p.DetailedPosition, p.Foot, p.BirthDate,
            p.Nationality, p.HeightCm, p.TeamId, p.Team?.Name, p.MarketValueEur, p.PhotoUrl,
            p.Source, p.ExternalId, p.WatchlistEntry is not null, p.CreatedAt, p.UpdatedAt,
            statsDto, PlayerProfileBuilder.RadarKeys(p.Position, statsDto));
    }

    public async Task<int> CreateAsync(PlayerUpsertDto dto, CancellationToken ct = default)
    {
        await EnsureTeamExistsAsync(dto.TeamId, ct);

        var now = DateTime.UtcNow;
        var player = new Player { Source = DataSource.Manual, CreatedAt = now, UpdatedAt = now };
        ApplyAll(dto, player);
        db.Players.Add(player);
        await db.SaveChangesAsync(ct);
        return player.Id;
    }

    ///<summary>
    ///U zawodnika z importu dane z importu (imię, nazwisko, pozycja, narodowość, drużyna)
    ///są tylko do odczytu; skaut zmienia pola, których import nie wypełnia:
    ///data urodzenia, wzrost, lepsza noga, wartość, zdjęcie
    ///</summary>
    public async Task UpdateAsync(int id, PlayerUpsertDto dto, CancellationToken ct = default)
    {
        var player = await db.Players.FindAsync([id], ct) ?? throw new NotFoundException("Zawodnik", id);

        if (player.Source == DataSource.Manual)
        {
            await EnsureTeamExistsAsync(dto.TeamId, ct);
            ApplyAll(dto, player);
        }
        else
        {
            ApplyScoutFields(dto, player);
        }

        player.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var player = await db.Players.FindAsync([id], ct) ?? throw new NotFoundException("Zawodnik", id);
        if (player.Source == DataSource.Import)
            throw new ConflictException(
                "Nie można usunąć zawodnika z importu",
                "Dane z importu są tylko do odczytu. Usuwać można tylko zawodników dodanych ręcznie.");

        db.Players.Remove(player);
        await db.SaveChangesAsync(ct);
    }

    ///<summary>Grupa porównawcza do percentyli: ten sam sezon, rozgrywki i pozycja, min. liczba minut</summary>
    private Task<List<PlayerSeasonStats>> GetComparisonGroupAsync(
        PlayerSeasonStats stats, Position position, CancellationToken ct) =>
        db.PlayerSeasonStats.AsNoTracking()
            .Where(s => s.Season == stats.Season
                        && s.Competition == stats.Competition
                        && s.Player.Position == position
                        && s.Minutes >= _opt.MinMinutesForPercentiles)
            .ToListAsync(ct);

    private async Task EnsureTeamExistsAsync(int? teamId, CancellationToken ct)
    {
        if (teamId is not null && !await db.Teams.AnyAsync(t => t.Id == teamId, ct))
            throw new FieldValidationException(nameof(PlayerUpsertDto.TeamId), "Wybrana drużyna nie istnieje.");
    }

    private static void ApplyAll(PlayerUpsertDto dto, Player p)
    {
        p.FirstName = dto.FirstName.Trim();
        p.LastName = dto.LastName.Trim();
        p.Position = dto.Position!.Value;
        p.Nationality = NullIfEmpty(dto.Nationality);
        p.TeamId = dto.TeamId;
        ApplyScoutFields(dto, p);
    }

    ///<summary>Pola wpisywane ręcznie przez skauta, edytowalne u każdego zawodnika</summary>
    private static void ApplyScoutFields(PlayerUpsertDto dto, Player p)
    {
        p.BirthDate = dto.BirthDate;
        p.HeightCm = dto.HeightCm;
        p.Foot = dto.Foot;
        p.MarketValueEur = dto.MarketValueEur;
        p.PhotoUrl = NullIfEmpty(dto.PhotoUrl);
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}