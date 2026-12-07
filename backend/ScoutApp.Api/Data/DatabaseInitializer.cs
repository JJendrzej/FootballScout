using Microsoft.EntityFrameworkCore;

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
                //Dopóki nie ma migracji, schemat tworzy EnsureCreated.
                //Po `dotnet ef migrations add InitialCreate` automatycznie przechodzimy na Migrate()
                if (db.Database.GetMigrations().Any())
                    await db.Database.MigrateAsync();
                else
                    await db.Database.EnsureCreatedAsync();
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
    }
}
