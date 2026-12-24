namespace ScoutApp.Api.Domain.Entities;

public class Note
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public string Content { get; set; } = "";
    ///<summary>Ocena skauta w skali 1–10</summary>
    public int? Rating { get; set; }
    public int? AuthorId { get; set; }
    public AppUser? Author { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
