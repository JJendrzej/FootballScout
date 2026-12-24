using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace ScoutApp.Api.Domain.Entities;

///<summary>konto uzytkownika</summary>
public class AppUser : IdentityUser<int>
{
    public string DisplayName { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    ///<summary>blokada przez admina = blokada bez końca (zwykła blokada po 5 złych hasłach trwa 15 min)</summary>
    public static readonly DateTimeOffset BlockedUntil = DateTimeOffset.MaxValue;

    [NotMapped]
    public bool IsBlocked => LockoutEnd == BlockedUntil;
}
