using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

///<summary>zarządzanie kontami</summary>
public interface IUserService
{
    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct = default);
    Task<UserDto> CreateAsync(CreateUserDto dto, CancellationToken ct = default);
    ///<summary>ustawia nowe hasło</summary>
    Task SetPasswordAsync(int id, SetPasswordDto dto, CancellationToken ct = default);
    ///<summary>Blokuje (true) albo odblokowuje (false) konto</summary>
    Task SetBlockedAsync(int id, bool blocked, CancellationToken ct = default);
}
