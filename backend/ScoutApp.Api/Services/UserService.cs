using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Auth;
using ScoutApp.Api.Data;
using ScoutApp.Api.Domain;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Errors;

namespace ScoutApp.Api.Services;

public class UserService(AppDbContext db, UserManager<AppUser> users, ICurrentUser currentUser) : IUserService
{
    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct = default)
    {
        //jedno zapytanie z rolami zamiast GetRolesAsync dla każdego konta osobno
        var rows = await db.Users.AsNoTracking()
            .OrderBy(u => u.DisplayName)
            .Select(u => new
            {
                User = u,
                Roles = db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .ToList(),
            })
            .ToListAsync(ct);

        return rows.Select(r => ToDto(r.User, r.Roles)).ToList();
    }

    public async Task<UserDto> CreateAsync(CreateUserDto dto, CancellationToken ct = default)
    {
        var userName = dto.UserName.Trim();
        var user = new AppUser
        {
            UserName = userName,
            DisplayName = dto.DisplayName.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

        ThrowIfFailed(await users.CreateAsync(user, dto.Password));
        ThrowIfFailed(await users.AddToRoleAsync(user, Roles.Scout));

        return ToDto(user, [Roles.Scout]);
    }

    public async Task SetPasswordAsync(int id, SetPasswordDto dto, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(id.ToString()) ?? throw new NotFoundException("Użytkownik", id);

        //najpierw walidacja nowego hasła: RemovePassword zapisuje od razu, po błędzie konto zostałoby bez hasła
        foreach (var validator in users.PasswordValidators)
            ThrowIfFailed(await validator.ValidateAsync(users, user, dto.Password));

        ThrowIfFailed(await users.RemovePasswordAsync(user));
        ThrowIfFailed(await users.AddPasswordAsync(user, dto.Password));

        //nowe hasło zdejmuje tymczasową blokadę po złych hasłach
        if (!user.IsBlocked) ThrowIfFailed(await users.SetLockoutEndDateAsync(user, null));
        ThrowIfFailed(await users.ResetAccessFailedCountAsync(user));
    }

    public async Task SetBlockedAsync(int id, bool blocked, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(id.ToString()) ?? throw new NotFoundException("Użytkownik", id);
        if (user.Id == currentUser.UserId)
            throw new ConflictException("Nie można zablokować własnego konta",
                "Administrator nie może zablokować samego siebie.");

        //blokada = lockout na zawsze
        ThrowIfFailed(await users.SetLockoutEnabledAsync(user, true));
        ThrowIfFailed(await users.SetLockoutEndDateAsync(user, blocked ? AppUser.BlockedUntil : null));
        ThrowIfFailed(await users.ResetAccessFailedCountAsync(user));
    }

    internal static UserDto ToDto(AppUser u, IEnumerable<string> roles) =>
        new(u.Id, u.UserName ?? "", u.DisplayName, roles.ToList(), u.CreatedAt, u.IsBlocked);

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (result.Succeeded) return;

        var field = result.Errors.First().Code.StartsWith("Password") ? "Password" : "UserName";
        var message = string.Join(" ", result.Errors
            .Where(e => e.Code.StartsWith("Password") == (field == "Password"))
            .Select(e => e.Description)
            .Distinct());
        throw new FieldValidationException(field, message);
    }
}
