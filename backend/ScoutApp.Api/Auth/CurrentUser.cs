using Microsoft.IdentityModel.JsonWebTokens;
using System.Security.Claims;
using ScoutApp.Api.Domain;

namespace ScoutApp.Api.Auth;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal Principal =>
        accessor.HttpContext?.User ?? throw new InvalidOperationException("Brak kontekstu HTTP.");

    //poza logowaniem nie da sie wejśćw żaden endpoint bez tokenu, brak id użytkownika w tokenie = błąd
    public int UserId => int.Parse(
        Principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? throw new InvalidOperationException("Brak zalogowanego użytkownika."));

    public bool IsAdmin => Principal.IsInRole(Roles.Admin);
}
