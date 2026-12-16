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

    //atak
    public int Goals { get; set; }
    public int PenaltyGoals { get; set; }
    public double Xg { get; set; }
    public double PenaltyXg { get; set; }
    public int Shots { get; set; }
    public int ShotsOnTarget { get; set; }

    //kreowanie
    public int Assists { get; set; }
    public double Xa { get; set; }
    public int KeyPasses { get; set; }
    public int SuccessfulDribbles { get; set; }
    ///<summary>prowadzenia piłki zbliżające ją do bramki o min. 25% (start x >= 48, długość >= 5 jardów)</summary>
    public int ProgressiveCarries { get; set; }
    public int PassesIntoBox { get; set; }
    ///<summary>bez rzutów rożnych i wolnych</summary>
    public int Crosses { get; set; }
    public int CrossesCompleted { get; set; }
    ///<summary>straty piłki: wybicie z piłki przez rywala (Dispossessed) + złe przyjęcie (Miscontrol)</summary>
    public int BallLosses { get; set; }

    //podania
    public int PassesAttempted { get; set; }
    public int PassesCompleted { get; set; }
    public int ProgressivePasses { get; set; }

    //obrona
    public int Tackles { get; set; }
    ///<summary>Wygrane odbiory (wynik Won / Success In Play / Success Out)</summary>
    public int TacklesWon { get; set; }
    public int Interceptions { get; set; }
    public int Pressures { get; set; }
    public int AerialsWon { get; set; }
    public int AerialsLost { get; set; }
    public int Clearances { get; set; }
    public int Blocks { get; set; }
    ///<summary>udane odzyskania bezpańskiej piłki (Ball Recovery bez recovery_failure)</summary>
    public int BallRecoveries { get; set; }

    //kartki
    public int YellowCards { get; set; }
    ///<summary>czerwone kartki, łącznie z drugą żółtą</summary>
    public int RedCards { get; set; }

    //bramkarz
    public int ShotsOnTargetFaced { get; set; }
    public int Saves { get; set; }
    public int GoalsConceded { get; set; }
    ///<summary>suma xG celnych strzałów rywali (xG przed strzałem)</summary>
    public double XgOnTargetFaced { get; set; }
    ///<summary>suma xG wszystkich strzałów rywali (także zablokowanych i niecelnych) oddanych, gdy bramkarz był na boisku</summary>
    public double XgFaced { get; set; }
    public int FullMatches { get; set; }
    public int CleanSheets { get; set; }
    /// <summary>przejęte dośrodkowania/piłki (Goal Keeper: Collected)</summary>
    public int Claims { get; set; }
    /// <summary>Wyjścia poza pole karne / interwencje na przedpolu</summary>
    public int SweeperActions { get; set; }
}
