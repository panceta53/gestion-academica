namespace Academic.Api.Auth;

/// <summary>
/// Rejects writes without <c>X-Requested-With</c>. A page of another origin cannot add that header
/// without a CORS preflight, which this API never grants.
/// </summary>
internal static class CsrfHeaderMiddleware
{
    private const string Header = "X-Requested-With";

    public static IApplicationBuilder UseCsrfHeader(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        var method = context.Request.Method;
        var writes = HttpMethods.IsPost(method) || HttpMethods.IsPut(method)
            || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

        return writes && string.IsNullOrWhiteSpace(context.Request.Headers[Header])
            ? Results.Problem("Solicitud no permitida.", statusCode: StatusCodes.Status403Forbidden)
                .ExecuteAsync(context)
            : next(context);
    });
}
