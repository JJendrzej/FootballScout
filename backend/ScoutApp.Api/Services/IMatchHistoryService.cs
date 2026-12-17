using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

public interface IMatchHistoryService
{
    ///<summary>mecze zawodnika od najnowszego</summary>
    Task<IReadOnlyList<PlayerMatchDto>> GetPlayerMatchesAsync(int playerId, CancellationToken ct = default);
}
