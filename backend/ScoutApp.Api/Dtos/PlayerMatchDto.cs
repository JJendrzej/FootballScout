using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Dtos;

///<summary>
///jeden mecz w historii zawodnika: wynik z perspektywy jego drużyny, minuty, pozycja,
///gole, asysty i kartki oraz statystyki dobrane do grupy pozycji
///Highlights w wierszu listy, Details po rozwinięciu)
///</summary>
public record PlayerMatchDto(
    int MatchId, DateOnly Date, int? MatchWeek,
    string TeamName, string OpponentName, bool IsHome,
    int TeamScore, int OpponentScore, MatchResult Result,
    int Minutes, bool Started, string? Position,
    int Goals, int Assists, int YellowCards, int RedCards, bool CleanSheet,
    IReadOnlyList<MatchStatDto> Highlights,
    IReadOnlyList<MatchStatDto> Details);