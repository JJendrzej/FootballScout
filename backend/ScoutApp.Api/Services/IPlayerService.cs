using ScoutApp.Api.Dtos;
namespace ScoutApp.Api.Services;

public interface IPlayerService
{
    /// <summary> Lista z wyszukiwaniem, filtrami, sortowaniem i paginacją </summary>
    Task<PagedResult<PlayerListItemDto>> GetListAsync(PlayerQuery query, CancellationToken ct = default);

    /// <summary> Profil ze statystykami sezonu i percentylami w obrębie pozycji</summary>
    Task<PlayerDetailDto> GetDetailAsync(int id, CancellationToken ct = default);

    ///<summary>Dodaje zawodnika ręcznie (Source = Manual), zwraca jego id </summary>
    Task<int> CreateAsync(PlayerUpsertDto dto, CancellationToken ct = default);

    /// <summary>U zawodnika z importu zmienia tylko pola edytowalne przez skauta</summary>
    Task UpdateAsync(int id, PlayerUpsertDto dto, CancellationToken ct = default);

    /// <summary>Usuwa zawodnika dodanego ręcznie; zawodnika z importu nie można usunąć</summary>
    Task DeleteAsync(int id, CancellationToken ct = default);
}