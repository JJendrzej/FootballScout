using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Dtos;

public record PlayerDetailDto(
    int Id, string FirstName, string LastName, Position Position, PreferredFoot? Foot,
    DateOnly? BirthDate, string? Nationality, int? HeightCm,
    int? TeamId, string? TeamName, decimal? MarketValueEur, string? PhotoUrl,
    DataSource Source, string? ExternalId, bool IsWatched,
    DateTime CreatedAt, DateTime UpdatedAt,
    SeasonStatsDto? Stats, IReadOnlyList<string> RadarKeys);
