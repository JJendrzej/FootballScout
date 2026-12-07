using System.ComponentModel.DataAnnotations;
using ScoutApp.Api.Domain;

namespace ScoutApp.Api.Dtos;

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public record TeamDto(int Id, string Name, string ShortName);

public class PlayerQuery
{
    public string? Search { get; set; }
    public Position? Position { get; set; }
    public int? TeamId { get; set; }
    public bool WatchedOnly { get; set; }
    public DataSource? Source { get; set; }
    public int? MinMinutes { get; set; }
    ///<summary>name | team | minutes | goals | xg</summary>
    public string? Sort { get; set; }
    ///<summary>asc | desc</summary>
    public string? Dir { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public record PlayerListItemDto(
    int Id, string FirstName, string LastName, Position Position,
    int? TeamId, string? TeamName, string? Nationality,
    DataSource Source, bool IsWatched,
    int? Matches, int? Minutes, int? Goals, int? Assists);

public record MetricValueDto(
    string Key, string Label, string Unit, string Group, int Decimals,
    double? Value, double? Percentile);

public record SeasonStatsDto(
    string Season, string Competition, int Matches, int Minutes, int Goals, int Assists,
    int CleanSheets, int GoalsConceded,
    bool BelowMinimumMinutes, int ComparisonGroupSize, int MinMinutes,
    IReadOnlyList<MetricValueDto> Metrics);

public record PlayerDetailDto(
    int Id, string FirstName, string LastName, Position Position, PreferredFoot? Foot,
    DateOnly? BirthDate, string? Nationality, int? HeightCm,
    int? TeamId, string? TeamName, decimal? MarketValueEur, string? PhotoUrl,
    DataSource Source, string? ExternalId, bool IsWatched,
    DateTime CreatedAt, DateTime UpdatedAt,
    SeasonStatsDto? Stats, IReadOnlyList<string> RadarKeys);

public class PlayerUpsertDto
{
    [Required(ErrorMessage = "Imię jest wymagane."), StringLength(100)]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Nazwisko jest wymagane."), StringLength(100)]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "Pozycja jest wymagana.")]
    public Position? Position { get; set; }

    public PreferredFoot? Foot { get; set; }
    public DateOnly? BirthDate { get; set; }

    [StringLength(80)]
    public string? Nationality { get; set; }

    [Range(140, 220, ErrorMessage = "Wzrost musi być w przedziale 140–220 cm.")]
    public int? HeightCm { get; set; }

    public int? TeamId { get; set; }

    [Range(typeof(decimal), "0", "1000000000", ErrorMessage = "Nieprawidłowa wartość rynkowa.")]
    public decimal? MarketValueEur { get; set; }

    [Url(ErrorMessage = "Nieprawidłowy adres URL."), StringLength(500)]
    public string? PhotoUrl { get; set; }
}

public record NoteDto(int Id, int PlayerId, string Content, int? Rating, DateTime CreatedAt, DateTime UpdatedAt);

public class NoteUpsertDto
{
    [Required(ErrorMessage = "Treść notatki jest wymagana."), StringLength(4000, MinimumLength = 1)]
    public string Content { get; set; } = "";

    [Range(1, 10, ErrorMessage = "Ocena musi być w skali 1–10.")]
    public int? Rating { get; set; }
}
