namespace ScoutApp.Api.Errors;

///<summary>zalogowany nie ma prawa do operacji np. edycja cudzej notatki</summary>
public sealed class ForbiddenException(string title, string detail) : ServiceException(title, detail)
{
    public override int StatusCode => StatusCodes.Status403Forbidden;
}
