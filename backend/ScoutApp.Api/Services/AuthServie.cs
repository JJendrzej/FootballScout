using Microsoft.AspNetCore.Identity;
using ScoutApp.Api.Auth;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Errors;

namespace ScoutApp.Api.Services;

public class AuthService(UserManager<AppUser> users, JwtTokenService tokens, TimeProvider clock) : IAuthService
{
    public async Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default)
    {
        //ten sam komunikat dla złego loginu i złego hasła, nie zdradzza , które z nich jest niepoprawne
        var user = await users.FindByNameAsync(dto.UserName.Trim()) ?? throw InvalidCredentials();

        if (user.IsBlocked)
            throw new UnauthorizedException("Konto zablokowane", "Konto zostało zablokowane przez administratora.");
        if (await users.IsLockedOutAsync(user))
            throw TemporarilyLocked(user);

        if (!await users.CheckPasswordAsync(user, dto.Password))
        {
            await users.AccessFailedAsync(user); //licznik nieudanych prób; po 5. Identity ustawia LockoutEnd
            throw await users.IsLockedOutAsync(user) ? TemporarilyLocked(user) : InvalidCredentials();
        }

        await users.ResetAccessFailedCountAsync(user);
        var roles = await users.GetRolesAsync(user);
        var (token, expiresAt) = tokens.CreateToken(user, roles);
        return new AuthResponseDto(token, expiresAt, UserService.ToDto(user, roles));
    }

    private static UnauthorizedException InvalidCredentials() =>
        new("Nieudane logowanie", "Nieprawidłowy login lub hasło.");

    private UnauthorizedException TemporarilyLocked(AppUser user)
    {
        var minutes = (int)Math.Ceiling(((user.LockoutEnd ?? clock.GetUtcNow()) - clock.GetUtcNow()).TotalMinutes);
        return new("Konto tymczasowo zablokowane",
            $"Zbyt wiele nieudanych prób logowania. Spróbuj ponownie za {Math.Max(minutes, 1)} min.");
    }
}
