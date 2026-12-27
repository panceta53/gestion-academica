namespace Academic.Api.Auth;

/// <summary>
/// The cookie that carries the session: out of reach of scripts and never sent across sites (RN-09).
/// </summary>
public static class SessionCookie
{
    public const string Name = "sesion";

    public static CookieOptions Options(TimeSpan? maxAge = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api",
        MaxAge = maxAge,
    };
}
