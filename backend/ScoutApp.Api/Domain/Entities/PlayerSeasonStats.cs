namespace ScoutApp.Api.Domain.Entities;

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
