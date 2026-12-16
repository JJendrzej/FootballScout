namespace ScoutApp.Api.Domain.Enums;

///<summary>Szczegółowa pozycja jak w etl, skrót do list i grupa do percentyli</summary>
public sealed record DetailedPositionInfo(string Label, string Short, Position Group);
public static class DetailedPositions
{
    public static readonly IReadOnlyList<DetailedPositionInfo> All =
    [
        new("Bramkarz", "BR", Position.Goalkeeper),
        new("Środkowy obrońca", "ŚO", Position.CentreBack),
        new("Lewy środkowy obrońca", "LŚO", Position.CentreBack),
        new("Prawy środkowy obrońca", "PŚO", Position.CentreBack),
        new("Lewy obrońca", "LO", Position.FullBack),
        new("Prawy obrońca", "PO", Position.FullBack),
        new("Lewy wahadłowy", "LWA", Position.FullBack),
        new("Prawy wahadłowy", "PWA", Position.FullBack),
        new("Defensywny pomocnik", "DP", Position.DefensiveMidfielder),
        new("Lewy defensywny pomocnik", "LDP", Position.DefensiveMidfielder),
        new("Prawy defensywny pomocnik", "PDP", Position.DefensiveMidfielder),
        new("Środkowy pomocnik", "ŚP", Position.CentralMidfielder),
        new("Lewy środkowy pomocnik", "LŚP", Position.CentralMidfielder),
        new("Prawy środkowy pomocnik", "PŚP", Position.CentralMidfielder),
        new("Ofensywny pomocnik", "OP", Position.AttackingMidfielder),
        new("Lewy ofensywny pomocnik", "LOP", Position.AttackingMidfielder),
        new("Prawy ofensywny pomocnik", "POP", Position.AttackingMidfielder),
        new("Lewy pomocnik", "LP", Position.Winger),
        new("Prawy pomocnik", "PP", Position.Winger),
        new("Lewy skrzydłowy", "LS", Position.Winger),
        new("Prawy skrzydłowy", "PS", Position.Winger),
        new("Środkowy napastnik", "ŚN", Position.Forward),
        new("Lewy napastnik", "LN", Position.Forward),
        new("Prawy napastnik", "PN", Position.Forward),
        new("Cofnięty napastnik", "CN", Position.Forward),
    ];

    public static readonly IReadOnlyDictionary<string, DetailedPositionInfo> ByLabel =
        All.ToDictionary(p => p.Label);
}
