using Academic.Application.Common.Results;
using FluentValidation;

namespace Academic.Application.Common.Handlers;

internal sealed class ValidatingCommandHandler<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner, IEnumerable<IValidator<TCommand>> validators)
    : ICommandHandler<TCommand, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default) =>
        await RequestValidation.CheckAsync(command, validators, cancellationToken) is { } error
            ? error
            : await inner.HandleAsync(command, cancellationToken);
}

internal sealed class ValidatingQueryHandler<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner, IEnumerable<IValidator<TQuery>> validators)
    : IQueryHandler<TQuery, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default) =>
        await RequestValidation.CheckAsync(query, validators, cancellationToken) is { } error
            ? error
            : await inner.HandleAsync(query, cancellationToken);
}

internal static class RequestValidation
{
    public static async Task<ResultError?> CheckAsync<TRequest>(
        TRequest request, IEnumerable<IValidator<TRequest>> validators, CancellationToken cancellationToken)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            failures.AddRange((await validator.ValidateAsync(request, cancellationToken)).Errors);
        }

        return failures.Count == 0
            ? null
            : ResultError.Validation(failures
                .GroupBy(failure => failure.PropertyName)
                .ToDictionary(field => field.Key, field => field.Select(failure => failure.ErrorMessage).ToArray()));
    }
}
