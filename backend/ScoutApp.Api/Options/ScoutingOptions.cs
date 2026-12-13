namespace ScoutApp.Api.Options;

///<summary>Ustawienia skautingu z sekcji Scouting w appsettings.json</summary>
public sealed class ScoutingOptions
{
    public const string SectionName = "Scouting";
    public string CurrentSeason { get; set; } = "2015/2016";
    public int MinMinutesForPercentiles { get; set; } = 450;
}
