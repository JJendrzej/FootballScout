using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Data;
using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

public class TeamService(AppDbContext db) : ITeamService
{
    public async Task<IReadOnlyList<TeamDto>> GetAllAsync(CancellationToken ct = default) =>
        await db.Teams.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TeamDto(t.Id, t.Name, t.ShortName))
            .ToListAsync(ct);
}
