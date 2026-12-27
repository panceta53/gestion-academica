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
        LogUnhandled(exception, httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Ocurrió un error inesperado.",
            },
            options: null,
            contentType: "application/problem+json",
            cancellationToken);

        return true;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception. TraceId: {TraceId}")]
    private partial void LogUnhandled(Exception exception, string traceId);
}
