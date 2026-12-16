namespace ScoutApp.Api.Dtos;

///<summary>Raport skauta: mecz obserwacji, oceny 1–5 (null = nieocenione) i opis</summary>
public record ScoutReportDto(
    string? ObservedMatch, DateOnly? ObservedOn,
    int? Technique, int? Speed, int? Physical, int? DecisionMaking, int? Potential,
    string? Strengths, string? Weaknesses, string? Summary,
    DateTime UpdatedAt);