namespace ScoutApp.Api.Domain;

///<summary>Skąd pochodzi rekord. Import = dane z ETL (tylko do odczytu), Manual = dodane przez skauta</summary>
public enum DataSource
{
    Import,
    Manual
}

///<summary>Uproszczone grupy pozycji, w obrębie których liczone są percentyle</summary>
public enum Position
{
    Goalkeeper,
    CentreBack,
    FullBack,
    DefensiveMidfielder,
    CentralMidfielder,
    AttackingMidfielder,
    Winger,
    Forward
}

public enum PreferredFoot
{
    Right,
    Left,
    Both
}

public static class Labels
{
    public static readonly IReadOnlyDictionary<Position, (string Label, string Short)> Positions =
        new Dictionary<Position, (string, string)>
        {
            [Position.Goalkeeper] = ("Bramkarz", "BR"),
            [Position.CentreBack] = ("Środkowy obrońca", "ŚO"),
            [Position.FullBack] = ("Boczny obrońca", "BO"),
            [Position.DefensiveMidfielder] = ("Defensywny pomocnik", "DP"),
            [Position.CentralMidfielder] = ("Środkowy pomocnik", "ŚP"),
            [Position.AttackingMidfielder] = ("Ofensywny pomocnik", "OP"),
            [Position.Winger] = ("Skrzydłowy", "SK"),
            [Position.Forward] = ("Napastnik", "N"),
        };

    public static readonly IReadOnlyDictionary<PreferredFoot, string> Feet =
        new Dictionary<PreferredFoot, string>
        {
            [PreferredFoot.Right] = "Prawa",
            [PreferredFoot.Left] = "Lewa",
            [PreferredFoot.Both] = "Obie",
        };
}
