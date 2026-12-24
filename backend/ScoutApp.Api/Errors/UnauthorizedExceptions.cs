namespace ScoutApp.Api.Errors;

///<summary>nieudane logowanie (zły login lub hasło, konto zablokowane)</summary>
public sealed class UnauthorizedException(string title, string detail) : ServiceException(title, detail)
{
    public override int StatusCode => StatusCodes.Status401Unauthorized;
}
