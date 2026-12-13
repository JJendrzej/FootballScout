using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

public interface ITeamService
{
    Task<IReadOnlyList<TeamDto>> GetAllAsync(CancellationToken ct = default);
}
