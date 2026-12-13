namespace ScoutApp.Api.Errors;

public sealed class NotFoundException(string resource, int id) : ServiceException($"Nie znaleziono: {resource}", $"{resource} o id {id} nie istnieje.")
{
public override int StatusCode => StatusCodes.Status404NotFound;
}

