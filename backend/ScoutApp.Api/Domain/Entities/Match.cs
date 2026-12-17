namespace ScoutApp.Api.Domain.Entities;

///<summary>Mecz z importu (StatsBomb): data, kolejka, gospodarz, gość i wynik</summary>
public class Match
{
    public int Id { get; set; }
    ///<summary>ID w źródle danych (match_id). Klucz do upsertu przy ponownym imporcie</summary>
    public string ExternalId { get; set; } = "";

    public string Season { get; set; } = "";
    public string Competition { get; set; } = "";
    public DateOnly MatchDate { get; set; }
    public int? MatchWeek { get; set; }

    public int HomeTeamId { get; set; }
    public Team HomeTeam { get; set; } = null!;
    public int AwayTeamId { get; set; }
    public Team AwayTeam { get; set; } = null!;

    public int HomeScore { get; set; }
    public int AwayScore { get; set; }

    public List<PlayerMatchStats> PlayerStats { get; set; } = new();
}
