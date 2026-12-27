namespace Academic.Infrastructure.Persistence;

/// <summary>
/// Collations that ship with PostgreSQL. The default one of the image compares bytes, which puts
/// "Álvaro" after "Zoe".
/// </summary>
internal static class Collations
{
    /// <summary>For ordering anything people read in Spanish, such as names.</summary>
    public const string Spanish = "es-x-icu";
}
