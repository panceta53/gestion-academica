namespace Academic.Application.Common.Results;

/// <summary>
/// The outcome of a use case: either its value or the error that prevented it.
/// </summary>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T value) => _value = value;

    private Result(ResultError error) => Error = error;

    public ResultError? Error { get; }

    public bool IsSuccess => Error is null;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(ResultError error) => new(error);
}
