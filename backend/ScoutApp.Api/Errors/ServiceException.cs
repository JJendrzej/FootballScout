using System.Security.Cryptography.X509Certificates;

namespace ScoutApp.Api.Errors;

/// <summary>
///Bazowy wyjątek warstwy serwisów: błąd po stronie żądania (4xx), a nie awaria serwera
///Zamieniany na odpowiedź ProblemDetails przez <see cref="ServiceExceptionHandler"/>.
/// </summary>
public abstract class ServiceException(string title, string? detail = null) : Exception(detail ?? title)
{
    public string Title { get; } = title;
    public string? Detail { get; } = detail;
    public abstract int StatusCode { get; }
}

