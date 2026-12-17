namespace ScoutApp.Api.Dtos;

///<summary>statystyka meczu do wyświetlenia: pełna nazwa, skrót do wiersza listy, grupa jak w profilu, wartość</summary>
public record MatchStatDto(string Key, string Label, string Short, string? Group, double? Value, int Decimals, string Unit);
