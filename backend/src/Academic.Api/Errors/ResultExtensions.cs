using Academic.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Academic.Api.Errors;

/// <summary>
/// Turns the outcome of a use case into its HTTP response: the value, or Problem Details.
/// </summary>
public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller) =>
        result.Error switch
        {
            null => controller.Ok(result.Value),
            { Kind: ErrorKind.Validation } error => controller.ValidationProblem(ToModelState(error)),
            { Kind: ErrorKind.NotFound } error =>
                controller.Problem(error.Detail, statusCode: StatusCodes.Status404NotFound),
            { Kind: ErrorKind.Conflict } error =>
                controller.Problem(error.Detail, statusCode: StatusCodes.Status409Conflict),
            { Kind: ErrorKind.Unauthorized } error =>
                controller.Problem(error.Detail, statusCode: StatusCodes.Status401Unauthorized),
            { Kind: ErrorKind.Forbidden } error =>
                controller.Problem(error.Detail, statusCode: StatusCodes.Status403Forbidden),
            { Kind: ErrorKind.TooManyRequests } error =>
                controller.Problem(error.Detail, statusCode: StatusCodes.Status429TooManyRequests),
            var error => throw new InvalidOperationException($"Unmapped error kind: {error.Kind}."),
        };

    private static ModelStateDictionary ToModelState(ResultError error)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in error.Fields)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(field, message);
            }
        }

        return modelState;
    }
}
