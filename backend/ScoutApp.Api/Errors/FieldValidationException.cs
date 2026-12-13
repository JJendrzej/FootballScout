namespace ScoutApp.Api.Errors;

public sealed class FieldValidationException(string field, string message) : ServiceException("Wystąpił błąd walidacji.", message)
{
    public string Field { get; } = field;
    public override int StatusCode => StatusCodes.Status400BadRequest;
}
