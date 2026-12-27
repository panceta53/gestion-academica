using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Academic.Infrastructure.Security;

public sealed class JwtOptions
{
    private const string Name = "academic-api";

    // HMAC-SHA256 needs a key at least as long as its output.
    private const int MinimumKeyBytes = 32;

    public string SigningKey { get; set; } = string.Empty;

    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromMinutes(60);

    public bool HasStrongKey =>
        !string.IsNullOrWhiteSpace(SigningKey) && Encoding.UTF8.GetByteCount(SigningKey) >= MinimumKeyBytes;

    internal SigningCredentials CreateSigningCredentials() => new(CreateKey(), SecurityAlgorithms.HmacSha256);

    internal static string Issuer => Name;

    internal static string Audience => Name;

    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = CreateKey(),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        RequireSignedTokens = true,
        RequireExpirationTime = true,
        ClockSkew = TimeSpan.Zero,
    };

    private SymmetricSecurityKey CreateKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
