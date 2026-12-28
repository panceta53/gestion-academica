namespace Academic.Application.Common.Results;

public enum ErrorKind
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    TooManyRequests,
    Forbidden,
}

/// <summary>
/// An expected failure of a use case. <see cref="Fields"/> is only filled for validation failures.
/// </summary>
public sealed record ResultError
{
    private ResultError(ErrorKind kind, string? detail, IReadOnlyDictionary<string, string[]> fields) =>
        (Kind, Detail, Fields) = (kind, detail, fields);

    public ErrorKind Kind { get; }

    public string? Detail { get; }

    public IReadOnlyDictionary<string, string[]> Fields { get; }

    public static ResultError Validation(IReadOnlyDictionary<string, string[]> fields) =>
        new(ErrorKind.Validation, null, fields);

    public static ResultError NotFound(string detail) => new(ErrorKind.NotFound, detail, NoFields);

    public static ResultError Conflict(string detail) => new(ErrorKind.Conflict, detail, NoFields);

    public static ResultError Unauthorized(string detail) => new(ErrorKind.Unauthorized, detail, NoFields);

    public static ResultError Forbidden(string detail) => new(ErrorKind.Forbidden, detail, NoFields);

    public static ResultError TooManyRequests(string detail) => new(ErrorKind.TooManyRequests, detail, NoFields);

    private static IReadOnlyDictionary<string, string[]> NoFields { get; } = new Dictionary<string, string[]>();
}
