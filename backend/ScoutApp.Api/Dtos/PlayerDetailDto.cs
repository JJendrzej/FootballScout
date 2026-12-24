using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Dtos;

public record PlayerDetailDto(
    int Id, string FirstName, string LastName, Position Position, string? DetailedPosition, PreferredFoot? Foot,
    DateOnly? BirthDate, string? Nationality, int? HeightCm,
    int? TeamId, string? TeamName, string? ClubName, decimal? MarketValueEur, string? PhotoUrl,
    DataSource Source, string? ExternalId, bool IsWatched,
    DateTime CreatedAt, DateTime UpdatedAt,
    int? CreatedByUserId, string? CreatedByName,
    SeasonStatsDto? Stats, IReadOnlyList<string> RadarKeys,
    ScoutReportDto? Report);
