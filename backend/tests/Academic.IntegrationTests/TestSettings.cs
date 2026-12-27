using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace Academic.IntegrationTests;

internal static class TestSettings
{
    /// <summary>
    /// A signing key generated on every run, so no key is stored in the repository.
    /// </summary>
    public static string SigningKey { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    // Every API the tests start needs a key; an explicit setting still overrides this one.
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "Runs before any test starts the API.")]
    internal static void Initialize() => Environment.SetEnvironmentVariable("Jwt__SigningKey", SigningKey);
}
