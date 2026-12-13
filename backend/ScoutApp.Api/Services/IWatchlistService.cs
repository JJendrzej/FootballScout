namespace ScoutApp.Api.Services;

public interface IWatchlistService
{
    ///<summary>Dodaje do obserwowanych (idempotentne - drugi raz nic nie zmienia)</summary>
    Task AddAsync(int playerId, CancellationToken ct = default);

    ///<summary>Usuwa z obserwowanych (idempotentne)</summary>
    Task RemoveAsync(int playerId, CancellationToken ct = default);
}
