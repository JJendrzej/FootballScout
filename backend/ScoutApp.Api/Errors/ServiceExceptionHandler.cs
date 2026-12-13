using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ScoutApp.Api.Errors;

/// <summary>
/// zamienia wyjątki warstwy serwisów na odpowiedzi ProblemDetails (RFC 9457
/// </summary>

public sealed class ServiceExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not ServiceException ex)
            return false; //pozostale wyjątki -> 500 domyślna obsługa

        ProblemDetails problem = ex is FieldValidationException v
            ? new ValidationProblemDetails(new Dictionary<string, string[]> { [v.Field] = [v.Message] })
            : new ProblemDetails { Title = ex.Title, Detail = ex.Detail };
        problem.Status = ex.StatusCode;
        context.Response.StatusCode = ex.StatusCode;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });

    }
}
