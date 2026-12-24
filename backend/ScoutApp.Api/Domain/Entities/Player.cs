using ScoutApp.Api.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScoutApp.Api.Domain.Entities;

public class Player
{
    public int Id { get; set; }
    public DataSource Source { get; set; }
    ///<summary>ID w źródle danych (np. player_id) Klucz do upsertu przy ponownym imporcie.</summary>
    public string? ExternalId { get; set; }

    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? Nationality { get; set; }
    public Position Position { get; set; }
    public string? DetailedPosition { get; set; }

    public int? TeamId { get; set; }
    public Team? Team { get; set; }
    ///<summary>Klub wpisany ręcznie przez skauta,zawodnicy spoza bazy</summary>
    public string? ClubName { get; set; }

    //Pola wpisywane ręcznie przez skauta - edytowalne także u zawodników z importu
    //Import ich nie wypełnia, ponowny import ich nie nadpisuje
    public DateOnly? BirthDate { get; set; }
    public int? HeightCm { get; set; }
    public PreferredFoot? Foot { get; set; }
    public decimal? MarketValueEur { get; set; }
    public string? PhotoUrl { get; set; }

    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<PlayerSeasonStats> SeasonStats { get; set; } = new();
    public List<PlayerMatchStats> MatchStats { get; set; } = new();
    public List<Note> Notes { get; set; } = new();
    public WatchlistEntry? WatchlistEntry { get; set; }
    public ScoutReport? ScoutReport { get; set; }

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}";
}
