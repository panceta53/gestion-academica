namespace Academic.Domain.Common;

/// <summary>
/// The name of a person (RN-01): 3 to 100 characters without the surrounding spaces.
/// </summary>
public static class PersonName
{
    public const int MinimumLength = 3;
    public const int MaximumLength = 100;

    public static bool HasValidLength(string? name) =>
        name?.Trim().Length is >= MinimumLength and <= MaximumLength;

    /// <summary>The name as it is kept: without the surrounding spaces.</summary>
    public static string From(string name) =>
        HasValidLength(name)
            ? name.Trim()
            : throw new ArgumentException(
                $"A name has from {MinimumLength} to {MaximumLength} characters.", nameof(name));
}
