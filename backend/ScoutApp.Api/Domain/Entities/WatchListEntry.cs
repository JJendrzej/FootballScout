namespace ScoutApp.Api.Domain.Entities;

public class WatchlistEntry
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public DateTime AddedAt { get; set; }
}
