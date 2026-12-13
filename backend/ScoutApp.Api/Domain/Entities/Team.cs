namespace ScoutApp.Api.Domain.Entities;

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string ShortName { get; set; } = "";
    ///<summary>ID w źródle danych (np. team_id). Null dla drużyn dodanych ręcznie</summary>
    public string? ExternalId { get; set; }

    public List<Player> Players { get; set; } = new();
}
