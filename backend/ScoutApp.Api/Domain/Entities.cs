using System.ComponentModel.DataAnnotations.Schema;

namespace ScoutApp.Api.Domain;

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string ShortName { get; set; } = "";
    ///<summary>ID w źródle danych (np. team_id). Null dla drużyn dodanych ręcznie</summary>
    public string? ExternalId { get; set; }

    public List<Player> Players { get; set; } = new();
}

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

    public int? TeamId { get; set; }
    public Team? Team { get; set; }

    //Pola wpisywane ręcznie przez skauta - edytowalne także u zawodników z importu
    //Import ich nie wypełnia, ponowny import ich nie nadpisuje
    public DateOnly? BirthDate { get; set; }
    public int? HeightCm { get; set; }
    public PreferredFoot? Foot { get; set; }
    public decimal? MarketValueEur { get; set; }
    public string? PhotoUrl { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<PlayerSeasonStats> SeasonStats { get; set; } = new();
    public List<Note> Notes { get; set; } = new();
    public WatchlistEntry? WatchlistEntry { get; set; }

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}";
}

///<summary>
///Agregat zawodnik × sezon liczony przez ETL. Trzymane sumy i minuty,
///wartości /90 liczone w <see cref="Services.MetricCatalog"/>.
///</summary>
public class PlayerSeasonStats
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;

    public string Season { get; set; } = "";
    public string Competition { get; set; } = "";

    public int Matches { get; set; }
    public int Minutes { get; set; }

    //Dane zdarzeniowe
    public int Goals { get; set; }
    public int Assists { get; set; }
    public double Xg { get; set; }
    public int Shots { get; set; }
    public int KeyPasses { get; set; }
    public int PassesAttempted { get; set; }
    public int PassesCompleted { get; set; }
    public int ProgressivePasses { get; set; }
    public int Tackles { get; set; }
    public int Interceptions { get; set; }
    public int SuccessfulDribbles { get; set; }
    public int Pressures { get; set; }

    //Dane bramkarskie (strzały rywali przypisane bramkarzowi, który był na boisku)
    public int ShotsOnTargetFaced { get; set; }
    public int Saves { get; set; }
    ///<summary>Stracone gole, łącznie z samobójczymi.</summary>
    public int GoalsConceded { get; set; }
    ///<summary>Suma xG celnych strzałów rywali (xG przed strzałem)</summary>
    public double XgOnTargetFaced { get; set; }
    ///<summary>Mecze rozegrane od pierwszej do ostatniej minuty</summary>
    public int FullMatches { get; set; }
    public int CleanSheets { get; set; }
    /// <summary>Przejęte dośrodkowania/piłki (Goal Keeper: Collected)</summary>
    public int Claims { get; set; }
    /// <summary>Wyjścia poza pole karne / interwencje na przedpolu.</summary>
    public int SweeperActions { get; set; }

}

public class Note
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public string Content { get; set; } = "";
    ///<summary>Ocena skauta w skali 1–10</summary>
    public int? Rating { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class WatchlistEntry
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public DateTime AddedAt { get; set; }
}
