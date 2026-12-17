namespace ScoutApp.Api.Domain.Entities;

///<summary>
///Agregat zawodnik × sezon liczony przez ETL. Trzymane sumy i minuty,
///wartości /90 liczone w MetricCatalog/>.
///Statystyki dziedziczone z StatLine/>.
///</summary>
public class PlayerSeasonStats : StatLine
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;

    public string Season { get; set; } = "";
    public string Competition { get; set; } = "";

    public int Matches { get; set; }
}
