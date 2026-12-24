namespace ScoutApp.Api.Options;

///<summary>ustawienia tokenów JWT</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "ScoutApp";
    public string Audience { get; set; } = "ScoutApp";
    ///<summary>min. 32 znaki</summary>
    public string Key { get; set; } = "";
    public int ExpiresMinutes { get; set; } = 480;
}
