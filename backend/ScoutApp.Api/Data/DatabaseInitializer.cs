using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ScoutApp.Api.Domain;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Options;

namespace ScoutApp.Api.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync();
                break;
            }
            catch (Npgsql.PostgresException ex) when (ex.SqlState is "28P01" or "28000" or "3D000")
            {
                //Złe hasło / brak użytkownika / brak bazy
                logger.LogCritical(
                    "Nie można zalogować się do PostgreSQL ({SqlState}: {Message}). " +
                    "Sprawdź connection string 'Default'. Jeśli jest lokalnie zainstalowany PostgreSQL, " +
                    "upewnij się, że łączysz się z bazą z Dockera (port 5433), a nie z lokalną (5432).",
                    ex.SqlState, ex.MessageText);
                throw;
            }
            catch (Exception ex) when (attempt < 10)
            {
                logger.LogWarning(ex, "Baza niedostępna (próba {Attempt}/10), ponawiam za 3 s...", attempt);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        await SeedRolesAndAdminAsync(scope.ServiceProvider, logger);
    }
    ///<summary>tworzy role Scout i Admin oraz konto administratora jeśli go jeszcze nie ma</summary>
    private static async Task SeedRolesAndAdminAsync(IServiceProvider sp, ILogger logger)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole<int>>>();
        foreach (var role in new[] { Roles.Scout, Roles.Admin })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<int>(role));

        var admin = sp.GetRequiredService<IOptions<AdminOptions>>().Value;
        var users = sp.GetRequiredService<UserManager<AppUser>>();
        if (await users.FindByNameAsync(admin.UserName) is not null) return;

        //asło admina z secrets, a bez niego losowe pokazane raz w logu
        var generated = string.IsNullOrWhiteSpace(admin.Password);
        var password = generated ? GeneratePassword() : admin.Password;

        var user = new AppUser
        {
            UserName = admin.UserName,
            DisplayName = admin.DisplayName,
            CreatedAt = DateTime.UtcNow,
        };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError("Nie udało się utworzyć konta admina: {Errors}",
                string.Join(" ", result.Errors.Select(e => e.Description)));
            return;
        }
        await users.AddToRoleAsync(user, Roles.Admin);
        if (generated)
            logger.LogWarning("Utworzono konto administratora {UserName} z wygenerowanym hasłem: {Password} " +
                "– zapisz je, nie pojawi się ponownie (zmiana: Użytkownicy -> Ustaw hasło).", admin.UserName, password);
        else
            logger.LogInformation("Utworzono konto administratora {UserName}.", admin.UserName);
    }

    ///<summary>losowe hasło 16 znaków spełniające wymagania Identity</summary>
    private static string GeneratePassword()
    {
        const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ", lower = "abcdefghijklmnopqrstuvwxyz", digits = "23456789", special = "!@#%*?";
        var chars = new[] { upper, lower, digits, special }
            .Select(set => RandomNumberGenerator.GetItems<char>(set, 1)[0])
            .Concat(RandomNumberGenerator.GetItems<char>(upper + lower + digits + special, 12))
            .ToArray();
        RandomNumberGenerator.Shuffle<char>(chars);
        return new string(chars);
    }
}
