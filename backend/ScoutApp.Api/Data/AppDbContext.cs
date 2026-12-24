using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Domain.Entities;
using Match = ScoutApp.Api.Domain.Entities.Match;

namespace ScoutApp.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser, IdentityRole<int>, int>(options)
{
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<PlayerSeasonStats> PlayerSeasonStats => Set<PlayerSeasonStats>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<WatchlistEntry> WatchlistEntries => Set<WatchlistEntry>();
    public DbSet<ScoutReport> ScoutReports => Set<ScoutReport>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<PlayerMatchStats> PlayerMatchStats => Set<PlayerMatchStats>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        //konfiguracja tabel Identity, potem własne encje
        base.OnModelCreating(b);

        //krótsze nazwy tabel Identity
        b.Entity<AppUser>(e =>
        {
            e.ToTable("users");
            e.Property(u => u.DisplayName).HasMaxLength(100).IsRequired();
        });
        b.Entity<IdentityRole<int>>().ToTable("roles");
        b.Entity<IdentityUserRole<int>>().ToTable("user_roles");
        b.Entity<IdentityUserClaim<int>>().ToTable("user_claims");
        b.Entity<IdentityUserLogin<int>>().ToTable("user_logins");
        b.Entity<IdentityUserToken<int>>().ToTable("user_tokens");
        b.Entity<IdentityRoleClaim<int>>().ToTable("role_claims");

        b.Entity<Team>(e =>
        {
            e.Property(t => t.Name).HasMaxLength(120).IsRequired();
            e.Property(t => t.ShortName).HasMaxLength(10);
            e.Property(t => t.ExternalId).HasMaxLength(50);
            e.HasIndex(t => t.ExternalId).IsUnique(); // upsert drużyn z ETL
        });

        b.Entity<Player>(e =>
        {
            e.Property(p => p.FirstName).HasMaxLength(100).IsRequired();
            e.Property(p => p.LastName).HasMaxLength(100).IsRequired();
            e.Property(p => p.Nationality).HasMaxLength(80);
            e.Property(p => p.ExternalId).HasMaxLength(50);
            e.Property(p => p.PhotoUrl).HasMaxLength(500);
            e.Property(p => p.Source).HasConversion<string>().HasMaxLength(16);
            e.Property(p => p.Position).HasConversion<string>().HasMaxLength(32);
            e.Property(p => p.DetailedPosition).HasMaxLength(40);
            e.Property(p => p.ClubName).HasMaxLength(120);
            e.Property(p => p.Foot).HasConversion<string>().HasMaxLength(8);
            e.Property(p => p.MarketValueEur).HasPrecision(14, 2);

            //Upsert przy ponownym imporcie idzie po Source, ExternalId
            e.HasIndex(p => new { p.Source, p.ExternalId }).IsUnique();
            e.HasIndex(p => p.LastName);

            e.HasOne(p => p.Team).WithMany(t => t.Players)
                .HasForeignKey(p => p.TeamId).OnDelete(DeleteBehavior.SetNull);
            //gdyby konto zostało usunięte nie usuwa dodanych zawodników, znika tylko podpis
            e.HasOne(p => p.CreatedBy).WithMany()
                .HasForeignKey(p => p.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<PlayerSeasonStats>(e =>
        {
            e.Property(s => s.Season).HasMaxLength(20).IsRequired();
            e.Property(s => s.Competition).HasMaxLength(80).IsRequired();
            e.HasIndex(s => new { s.PlayerId, s.Season, s.Competition }).IsUnique();
            e.HasOne(s => s.Player).WithMany(p => p.SeasonStats)
                .HasForeignKey(s => s.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Note>(e =>
        {
            e.Property(n => n.Content).HasMaxLength(4000).IsRequired();
            e.HasOne(n => n.Player).WithMany(p => p.Notes)
                .HasForeignKey(n => n.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(n => n.Author).WithMany()
                .HasForeignKey(n => n.AuthorId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<WatchlistEntry>(e =>
        {
            e.HasIndex(w => w.PlayerId).IsUnique();
            e.HasOne(w => w.Player).WithOne(p => p.WatchlistEntry)
                .HasForeignKey<WatchlistEntry>(w => w.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ScoutReport>(e =>
        {
            e.Property(r => r.ObservedMatch).HasMaxLength(200);
            e.Property(r => r.Strengths).HasMaxLength(2000);
            e.Property(r => r.Weaknesses).HasMaxLength(2000);
            e.Property(r => r.Summary).HasMaxLength(2000);
            e.HasIndex(r => r.PlayerId).IsUnique(); //jeden raport na zawodnika
            e.HasOne(r => r.Player).WithOne(p => p.ScoutReport)
                .HasForeignKey<ScoutReport>(r => r.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Match>(e =>
        {
            e.Property(m => m.ExternalId).HasMaxLength(50).IsRequired();
            e.Property(m => m.Season).HasMaxLength(20).IsRequired();
            e.Property(m => m.Competition).HasMaxLength(80).IsRequired();
            e.HasIndex(m => m.ExternalId).IsUnique(); //upsert meczów z ETL
            e.HasOne(m => m.HomeTeam).WithMany()
                .HasForeignKey(m => m.HomeTeamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(m => m.AwayTeam).WithMany()
                .HasForeignKey(m => m.AwayTeamId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<PlayerMatchStats>(e =>
        {
            e.Property(s => s.Position).HasMaxLength(40);
            e.HasIndex(s => new { s.PlayerId, s.MatchId }).IsUnique(); //upsert z ETL, jeden wiersz na mecz
            e.HasOne(s => s.Player).WithMany(p => p.MatchStats)
                .HasForeignKey(s => s.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.Match).WithMany(m => m.PlayerStats)
                .HasForeignKey(s => s.MatchId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.Team).WithMany()
                .HasForeignKey(s => s.TeamId).OnDelete(DeleteBehavior.Restrict);
        });

        ApplySnakeCaseNames(b);
    }

    /// <summary>
    /// Nazwy tabel i kolumn w snake_case (players, player_season_stats,...),
    /// żeby ETL i ręczne zapytania SQL nie wymagały cudzysłowów
    /// </summary>
    private static void ApplySnakeCaseNames(ModelBuilder b)
    {
        foreach (var entity in b.Model.GetEntityTypes())
        {
            entity.SetTableName(ToSnake(entity.GetTableName()!));
            foreach (var prop in entity.GetProperties())
                prop.SetColumnName(ToSnake(prop.Name));
            foreach (var key in entity.GetKeys())
                key.SetName(ToSnake(key.GetName()!));
            foreach (var fk in entity.GetForeignKeys())
                fk.SetConstraintName(ToSnake(fk.GetConstraintName()!));
            foreach (var index in entity.GetIndexes())
                index.SetDatabaseName(ToSnake(index.GetDatabaseName()!));
        }
    }

    private static string ToSnake(string name) =>
        Regex.Replace(name, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
}
