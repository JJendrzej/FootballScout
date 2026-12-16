using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Dtos;

public class PlayerQuery
{
    public string? Search { get; set; }
    public Position? Position { get; set; }
    public int? TeamId { get; set; }
    public bool WatchedOnly { get; set; }
    public DataSource? Source { get; set; }
    public int? MinMinutes { get; set; }
    ///<summary>name | position | team | matches | minutes | goals | assists</summary>
    public string? Sort { get; set; }
    ///<summary>asc | desc</summary>
    public string? Dir { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
