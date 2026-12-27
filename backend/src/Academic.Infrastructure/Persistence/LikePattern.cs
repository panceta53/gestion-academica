namespace Academic.Infrastructure.Persistence;

/// <summary>
/// Patterns for LIKE that take what was typed as text, not as wildcards.
/// </summary>
internal static class LikePattern
{
    public const string Escape = "\\";

    public static string Containing(string text) =>
        $"%{text.Replace(Escape, Escape + Escape).Replace("%", Escape + "%").Replace("_", Escape + "_")}%";
}
