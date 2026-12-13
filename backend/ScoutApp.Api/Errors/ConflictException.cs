namespace ScoutApp.Api.Errors;

/// <summary>
/// Operacja sprzeczna z regułą biznesową (np. usunięcie zawodnika z importu)
/// </summary>
public sealed class ConflictException(string title, string detail) : ServiceException(title, detail)
{
    public override int StatusCode => StatusCodes.Status409Conflict;
}
