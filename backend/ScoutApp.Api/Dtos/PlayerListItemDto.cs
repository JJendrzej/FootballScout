using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Dtos;

public record PlayerListItemDto(
    int Id, string FirstName, string LastName, Position Position,
    int? TeamId, string? TeamName, string? Nationality,
    DataSource Source, bool IsWatched,
    int? Matches, int? Minutes, int? Goals, int? Assists);
