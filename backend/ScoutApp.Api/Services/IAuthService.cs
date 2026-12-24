using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

public interface IAuthService
{
    ///<summary>sprawdza login i hasło, zwraca token JWT</summary>
    Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default);
}
