namespace ScoutApp.Api.Options;

///<summary>konto administratora tworzone przy pierwszym starcie</summary>
public sealed class AdminOptions
{
    public const string SectionName = "Admin";
    public string UserName { get; set; } = "admin";
    public string DisplayName { get; set; } = "Administrator";
    public string Password { get; set; } = "";
}
