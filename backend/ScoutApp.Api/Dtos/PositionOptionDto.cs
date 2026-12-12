using ScoutApp.Api.Domain.Enums;
namespace ScoutApp.Api.Dtos;

public record PositionOptionDto(Position Value, string Label, string Short);
