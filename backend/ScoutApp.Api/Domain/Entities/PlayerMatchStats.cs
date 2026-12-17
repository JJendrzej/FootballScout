namespace ScoutApp.Api.Domain.Entities;

///<summary>
///statystyki zawodnika w jednym meczu (historia meczów), liczone przez ETL
///te same pola co w sezonie StatLine, więc suma meczów = <see cref="PlayerSeasonStats"/>
///</summary>
public class PlayerMatchStats : StatLine
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public int MatchId { get; set; }
    public Match Match { get; set; } = null!;
    ///<summary>drużyna, w której zawodnik grał w tym meczu</summary>
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;

    public bool Started { get; set; }
    public string? Position { get; set; }
}
