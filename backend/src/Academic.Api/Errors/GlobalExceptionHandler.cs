using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace Academic.Api.Errors;

/// <summary>
/// Turns any unhandled exception into a Problem Details response without internal details.
/// </summary>
public sealed partial class GlobalExceptionHandler(ILogger<GlobalExceptionHandler>? logger = null) : IExceptionHandler
{
    private readonly ILogger _logger = logger ?? NullLogger<GlobalExceptionHandler>.Instance;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // A body over its limit is the fault of the caller, and the server says which status it is.
        var (status, title) = exception is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }
            ? (StatusCodes.Status413PayloadTooLarge, "La solicitud es demasiado grande.")
            : (StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado.");
        if (status == StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(exception, httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = status,
                Title = title,
            },
            options: null,
            contentType: "application/problem+json",
            cancellationToken);

        return true;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception. TraceId: {TraceId}")]
    private partial void LogUnhandled(Exception exception, string traceId);
}
