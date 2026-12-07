using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Services;

namespace ScoutApp.Api.Controllers;

[ApiController]
[Route("api/players")]
public class PlayersController(AppDbContext db, IOptions<ScoutingOptions> options) : ControllerBase
{
    private readonly ScoutingOptions _opt = options.Value;

    ///<summary>Lista zawodników z wyszukiwaniem, filtrami, sortowaniem i stronicowaniem</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<PlayerListItemDto>>> List([FromQuery] PlayerQuery q, CancellationToken ct)
    {
        var season = _opt.CurrentSeason;
        var query = db.Players.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = $"%{q.Search.Trim()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.FirstName + " " + p.LastName, term) ||
                EF.Functions.ILike(p.LastName + " " + p.FirstName, term));
        }
        if (q.Position is not null) query = query.Where(p => p.Position == q.Position);
        if (q.TeamId is not null) query = query.Where(p => p.TeamId == q.TeamId);
        if (q.Source is not null) query = query.Where(p => p.Source == q.Source);
        if (q.WatchedOnly) query = query.Where(p => p.WatchlistEntry != null);
        if (q.MinMinutes is > 0)
            query = query.Where(p => p.SeasonStats.Any(s => s.Season == season && s.Minutes >= q.MinMinutes));

        var total = await query.CountAsync(ct);
        query = ApplySort(query, q.Sort, string.Equals(q.Dir, "desc", StringComparison.OrdinalIgnoreCase), season);

        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 100);

        var rows = await query
            .Skip((page - 1) * size)
            .Take(size)
            .Select(p => new
            {
                p.Id, p.FirstName, p.LastName, p.Position, p.TeamId,
                TeamName = p.Team != null ? p.Team.Name : null,
                p.Nationality, p.Source,
                IsWatched = p.WatchlistEntry != null,
                Stats = p.SeasonStats
                    .Where(s => s.Season == season)
                    .Select(s => new { s.Matches, s.Minutes, s.Goals, s.Assists, s.Xg })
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

    private static IQueryable<Player> ApplySort(IQueryable<Player> query, string? sort, bool desc, string season)
    {
        switch (sort?.ToLowerInvariant())
        {
            case "team":
                return desc
                    ? query.OrderByDescending(p => p.Team!.Name).ThenBy(p => p.LastName)
                    : query.OrderBy(p => p.Team!.Name).ThenBy(p => p.LastName);
            case "minutes":
                return SortByStat(query, p => p.SeasonStats.Where(s => s.Season == season).Select(s => (double?)s.Minutes).FirstOrDefault(), desc, season);
            case "goals":
                return SortByStat(query, p => p.SeasonStats.Where(s => s.Season == season).Select(s => (double?)s.Goals).FirstOrDefault(), desc, season);
            case "matches":
                return SortByStat(query, p => p.SeasonStats.Where(s => s.Season == season).Select(s => (double?)s.Matches).FirstOrDefault(), desc, season);
            case "assists":
                return SortByStat(query, p => p.SeasonStats.Where(s => s.Season == season).Select(s => (double?)s.Assists).FirstOrDefault(), desc, season);
            default:
                return desc
                    ? query.OrderByDescending(p => p.LastName).ThenByDescending(p => p.FirstName)
                    : query.OrderBy(p => p.LastName).ThenBy(p => p.FirstName);
        }
    }

    ///<summary>Zawodnicy bez statystyk zawsze na końcu, niezależnie od kierunku</summary>
    private static IQueryable<Player> SortByStat(
        IQueryable<Player> query, Expression<Func<Player, double?>> key, bool desc, string season)
    {
        var ordered = query.OrderBy(p => !p.SeasonStats.Any(s => s.Season == season));
        ordered = desc ? ordered.ThenByDescending(key) : ordered.ThenBy(key);
        return ordered.ThenBy(p => p.LastName);
    }

    ///<summary>Profil zawodnika ze statystykami sezonu i percentylami w obrębie pozycji</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PlayerDetailDto>> Get(int id, CancellationToken ct)
    {
        var p = await db.Players.AsNoTracking()
            .Include(x => x.Team)
            .Include(x => x.WatchlistEntry)
            .Include(x => x.SeasonStats)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return NotFound();

        var stats = p.SeasonStats.FirstOrDefault(s => s.Season == _opt.CurrentSeason)
                    ?? p.SeasonStats.OrderByDescending(s => s.Season).FirstOrDefault();

        SeasonStatsDto? statsDto = null;
        if (stats is not null)
        {
            var peers = await db.PlayerSeasonStats.AsNoTracking()
                .Where(s => s.Season == stats.Season
                            && s.Competition == stats.Competition
                            && s.Player.Position == p.Position
                            && s.Minutes >= _opt.MinMinutesForPercentiles)
                .ToListAsync(ct);
            statsDto = PlayerProfileBuilder.BuildSeasonStats(stats, peers, _opt.MinMinutesForPercentiles, p.Position);
        }

        return new PlayerDetailDto(
            p.Id, p.FirstName, p.LastName, p.Position, p.Foot, p.BirthDate,
            p.Nationality, p.HeightCm, p.TeamId, p.Team?.Name, p.MarketValueEur, p.PhotoUrl,
            p.Source, p.ExternalId, p.WatchlistEntry is not null, p.CreatedAt, p.UpdatedAt,
            statsDto, PlayerProfileBuilder.RadarKeys(p.Position, statsDto));
    }

    ///<summary>Dodanie zawodnika ręcznie (source = Manual)</summary>
    [HttpPost]
    public async Task<ActionResult> Create(PlayerUpsertDto dto, CancellationToken ct)
    {
        if (!await TeamExists(dto.TeamId, ct)) return TeamValidationProblem();

        var now = DateTime.UtcNow;
        var player = new Player { Source = DataSource.Manual, CreatedAt = now, UpdatedAt = now };
        ApplyAll(dto, player);
        db.Players.Add(player);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = player.Id }, new { player.Id });
    }

    ///<summary>
    ///Edycja. U zawodnika z importu dane z importu (imię, nazwisko, pozycja, narodowość, drużyna)
    ///są tylko do odczytu; skaut zmienia pola, których import nie wypełnia:
    ///data urodzenia, wzrost, lepsza noga, wartość, zdjęcie
    ///</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult> Update(int id, PlayerUpsertDto dto, CancellationToken ct)
    {
        var player = await db.Players.FindAsync([id], ct);
        if (player is null) return NotFound();

        if (player.Source == DataSource.Manual)
        {
            if (!await TeamExists(dto.TeamId, ct)) return TeamValidationProblem();
            ApplyAll(dto, player);
        }
        else
        {
            ApplyScoutFields(dto, player);
        }

        player.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id, CancellationToken ct)
    {
        var player = await db.Players.FindAsync([id], ct);
        if (player is null) return NotFound();
        if (player.Source == DataSource.Import)
            return Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Nie można usunąć zawodnika z importu",
                detail: "Dane z importu są tylko do odczytu. Usuwać można tylko zawodników dodanych ręcznie.");

        db.Players.Remove(player);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut("{id:int}/watchlist")]
    public async Task<ActionResult> Watch(int id, CancellationToken ct)
    {
        if (!await db.Players.AnyAsync(p => p.Id == id, ct)) return NotFound();
        if (!await db.WatchlistEntries.AnyAsync(w => w.PlayerId == id, ct))
        {
            db.WatchlistEntries.Add(new WatchlistEntry { PlayerId = id, AddedAt = DateTime.UtcNow });
            await db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    [HttpDelete("{id:int}/watchlist")]
    public async Task<ActionResult> Unwatch(int id, CancellationToken ct)
    {
        var entry = await db.WatchlistEntries.FirstOrDefaultAsync(w => w.PlayerId == id, ct);
        if (entry is not null)
        {
            db.WatchlistEntries.Remove(entry);
            await db.SaveChangesAsync(ct);
        }
        return NoContent();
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

    ///<summary>Pola wpisywane ręcznie przez skauta - edytowalne u każdego zawodnika</summary>
    private static void ApplyScoutFields(PlayerUpsertDto dto, Player p)
    {
        p.BirthDate = dto.BirthDate;
        p.HeightCm = dto.HeightCm;
        p.Foot = dto.Foot;
        p.MarketValueEur = dto.MarketValueEur;
        p.PhotoUrl = NullIfEmpty(dto.PhotoUrl);
    }

    private async Task<bool> TeamExists(int? teamId, CancellationToken ct) =>
        teamId is null || await db.Teams.AnyAsync(t => t.Id == teamId, ct);

    private ActionResult TeamValidationProblem()
    {
        ModelState.AddModelError(nameof(PlayerUpsertDto.TeamId), "Wybrana drużyna nie istnieje.");
        return ValidationProblem(ModelState);
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
