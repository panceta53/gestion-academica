using System.Globalization;
using System.Security.Claims;
using Academic.Application.Auth;
using Academic.Domain.Users;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Academic.Api.Auth;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private const string TeacherClaim = "teacher_id";

    public int Id => int.Parse(Claim(JwtRegisteredClaimNames.Sub)!, CultureInfo.InvariantCulture);

    public UserRole Role => Enum.Parse<UserRole>(Claim(ClaimTypes.Role)!);

    public int? TeacherId =>
        Claim(TeacherClaim) is { } value ? int.Parse(value, CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// The identity of a request, built from the stored account rather than from the token.
    /// </summary>
    public static ClaimsPrincipal CreatePrincipal(UserAccount account, string authenticationType)
    {
        var identity = new ClaimsIdentity(authenticationType, JwtRegisteredClaimNames.Sub, ClaimTypes.Role);
        identity.AddClaim(new(JwtRegisteredClaimNames.Sub, account.Id.ToString(CultureInfo.InvariantCulture)));
        identity.AddClaim(new(ClaimTypes.Role, account.Role.ToString()));
        if (account.TeacherId is { } teacherId)
        {
            identity.AddClaim(new(TeacherClaim, teacherId.ToString(CultureInfo.InvariantCulture)));
        }

        return new ClaimsPrincipal(identity);
    }

    private string? Claim(string type) =>
        (accessor.HttpContext ?? throw new InvalidOperationException("There is no current request."))
            .User.FindFirstValue(type);
}
