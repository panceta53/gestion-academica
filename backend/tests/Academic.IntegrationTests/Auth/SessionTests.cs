using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Academic.IntegrationTests.Auth;

[Trait("HU", "BE-AUT-01")]
public sealed class SessionTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
{
    private const string InvalidSession = "Sesión no válida.";
    private const string Forbidden = "Solicitud no permitida.";

    public Task InitializeAsync() => database.ExecuteAsync("UPDATE \"Usuario\" SET activo = true");

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Me_answers_the_user_of_the_session()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(AuthApi.Teacher);

        var response = await client.SendWithSessionAsync(HttpMethod.Get, "/api/auth/me", token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        user.EnumerateObject().Select(property => property.Name)
            .ShouldBe(["id", "correo", "rol", "idProfesor", "nombreProfesor"], ignoreOrder: true);
        user.GetProperty("correo").GetString().ShouldBe(AuthApi.Teacher);
        user.GetProperty("rol").GetString().ShouldBe("Profesor");
        user.GetProperty("nombreProfesor").GetString().ShouldBe("Ana Torres");
    }

    [Theory]
    [InlineData("/api/auth/me")]
    [InlineData("/test/secured")]
    public async Task A_request_without_a_session_answers_401(string url)
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();

        var response = await client.SendWithSessionAsync(HttpMethod.Get, url, token: null);

        await ShouldBeProblemAsync(response, HttpStatusCode.Unauthorized, InvalidSession);
    }

    [Fact]
    public async Task Health_needs_no_session()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();

        (await client.GetAsync("/health")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/v1")]
    public async Task The_documentation_needs_no_session_in_development(string url)
    {
        await using var factory = AuthApi.Create("Host=unused", host => host.UseEnvironment("Development"));
        using var client = factory.CreateBrowser();

        (await client.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // GAP-05: 60 minutes by default, and configurable.
    [Fact]
    public async Task The_length_of_the_session_is_configurable()
    {
        await using var factory = AuthApi.Create(
            database.ConnectionString, host => host.UseSetting("Jwt:SessionMinutes", "5"));
        using var client = factory.CreateBrowser();

        var response = await client.LoginAsync(AuthApi.Admin, AuthApi.Password);

        AuthApi.SessionCookie(response).ToLowerInvariant().Split("; ").ShouldContain("max-age=300");
    }

    // Control for the rejected tokens below: the same construction, done right, is accepted.
    [Fact]
    public async Task A_well_signed_token_is_accepted()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();

        var response = await client.SendWithSessionAsync(
            HttpMethod.Get, "/api/auth/me", Token("HS256", TestSettings.SigningKey, TimeSpan.FromMinutes(5)));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("none", null, 5)]
    [InlineData("HS256", "another-signing-key-of-at-least-32-bytes", 5)]
    [InlineData("HS256", "", -1)]
    public async Task A_forged_or_expired_token_answers_401(string algorithm, string? key, int minutesLeft)
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();
        var token = Token(algorithm, key is "" ? TestSettings.SigningKey : key, TimeSpan.FromMinutes(minutesLeft));

        var response = await client.SendWithSessionAsync(HttpMethod.Get, "/api/auth/me", token);

        await ShouldBeProblemAsync(response, HttpStatusCode.Unauthorized, InvalidSession);
    }

    // Each one is signed with the right key and differs from an accepted token in a single thing.
    [Theory]
    [InlineData("HS256", "another-issuer", "academic-api", true)]
    [InlineData("HS256", "academic-api", "another-audience", true)]
    [InlineData("HS256", "academic-api", "academic-api", false)]
    [InlineData("HS512", "academic-api", "academic-api", true)]
    public async Task A_well_signed_token_with_one_wrong_part_answers_401(
        string algorithm, string issuer, string audience, bool expires)
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();
        var token = Token(
            algorithm, TestSettings.SigningKey, expires ? TimeSpan.FromMinutes(5) : null, issuer, audience);

        var response = await client.SendWithSessionAsync(HttpMethod.Get, "/api/auth/me", token);

        await ShouldBeProblemAsync(response, HttpStatusCode.Unauthorized, InvalidSession);
    }

    [Fact]
    public async Task A_token_with_an_altered_signature_answers_401()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(AuthApi.Admin);
        var signature = token.LastIndexOf('.') + 1;
        var altered = token[..signature] + (token[signature] == 'A' ? 'B' : 'A') + token[(signature + 1)..];

        var response = await client.SendWithSessionAsync(HttpMethod.Get, "/api/auth/me", altered);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_token_is_only_read_from_the_cookie()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(AuthApi.Admin);
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var response = await client.GetAsync("/api/auth/me");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // Scenario 2 @RN-16
    [Fact]
    public async Task A_deactivated_user_loses_the_session_at_once()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(AuthApi.Teacher);
        (await client.SendWithSessionAsync(HttpMethod.Get, "/test/secured", token))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        await database.ExecuteAsync($"UPDATE \"Usuario\" SET activo = false WHERE correo = '{AuthApi.Teacher}'");

        await ShouldBeProblemAsync(
            await client.SendWithSessionAsync(HttpMethod.Get, "/test/secured", token),
            HttpStatusCode.Unauthorized,
            InvalidSession);
        (await client.SendWithSessionAsync(HttpMethod.Get, "/api/auth/me", token))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // RN-16: the role is read on every request, not taken from the token.
    [Fact]
    public async Task A_change_of_role_applies_to_the_current_session()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();
        await database.ExecuteAsync(
            """
            INSERT INTO "Usuario" (correo, "contrasenaHash", rol, "idProfesor")
            SELECT 'deputy@colegio.edu.co', "contrasenaHash", 'Administrador', NULL
            FROM "Usuario" WHERE correo = 'admin@colegio.edu.co';
            """);
        var token = await client.SignInAsync("deputy@colegio.edu.co");
        (await client.SendWithSessionAsync(HttpMethod.Get, "/test/secured/admin", token))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        await database.ExecuteAsync(
            """
            INSERT INTO "Profesor" (nombre) VALUES ('Deputy Teacher');
            UPDATE "Usuario" SET rol = 'Profesor', "idProfesor" = currval(pg_get_serial_sequence('"Profesor"', 'id'))
            WHERE correo = 'deputy@colegio.edu.co';
            """);

        await ShouldBeProblemAsync(
            await client.SendWithSessionAsync(HttpMethod.Get, "/test/secured/admin", token),
            HttpStatusCode.Forbidden,
            "No tiene permisos para realizar esta acción.");
    }

    // Scenario 4 @RN-09
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task A_write_without_the_custom_header_answers_403_and_does_nothing(string method)
    {
        await using var factory = CreateApi();
        using var signedIn = factory.CreateBrowser();
        var token = await signedIn.SignInAsync(AuthApi.Admin);
        using var client = factory.CreateBrowser(csrfHeader: false);

        var rejected = await client.SendWithSessionAsync(new HttpMethod(method), "/test/secured", token);
        var writes = await signedIn.SendWithSessionAsync(HttpMethod.Get, "/test/secured", token);
        var accepted = await signedIn.SendWithSessionAsync(new HttpMethod(method), "/test/secured", token);

        await ShouldBeProblemAsync(rejected, HttpStatusCode.Forbidden, Forbidden);
        (await writes.Content.ReadAsStringAsync()).ShouldBe("0");
        accepted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/logout")]
    public async Task Sign_in_and_sign_out_also_need_the_custom_header(string url)
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser(csrfHeader: false);

        var response = await client.SendWithSessionAsync(HttpMethod.Post, url, token: null);

        await ShouldBeProblemAsync(response, HttpStatusCode.Forbidden, Forbidden);
    }

    [Fact]
    public async Task Logout_removes_the_cookie_even_without_a_session()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateBrowser();

        var response = await client.SendWithSessionAsync(HttpMethod.Post, "/api/auth/logout", token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var attributes = AuthApi.SessionCookie(response).ToLowerInvariant().Split("; ");
        attributes[0].ShouldBe("sesion=");
        attributes.ShouldContain("expires=thu, 01 jan 1970 00:00:00 gmt");
        attributes.ShouldContain("path=/api");
        attributes.ShouldContain("httponly");
        attributes.ShouldContain("secure");
        attributes.ShouldContain("samesite=strict");
    }

    // Signing out must work, and drop the cookie, whatever state the database is in.
    [Fact]
    public async Task Logout_with_a_session_works_while_the_database_is_unreachable()
    {
        await using var online = CreateApi();
        using var signedIn = online.CreateBrowser();
        var token = await signedIn.SignInAsync(AuthApi.Admin);
        await using var factory = AuthApi.Create("Host=127.0.0.1;Port=1;Username=none;Database=none;Timeout=1");
        using var client = factory.CreateBrowser();

        var response = await client.SendWithSessionAsync(HttpMethod.Post, "/api/auth/logout", token);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        AuthApi.SessionCookie(response).ShouldStartWith("sesion=;");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1.5")]
    [InlineData("an-hour")]
    [InlineData("")]
    public void Api_does_not_start_with_a_session_length_that_is_not_a_positive_integer(string minutes)
    {
        using var factory = AuthApi.Create("Host=unused", host => host.UseSetting("Jwt:SessionMinutes", minutes));

        var error = Should.Throw<InvalidOperationException>(() => factory.CreateClient());

        error.Message.ShouldContain("Jwt__SessionMinutes");
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("too-short")]
    public void Api_does_not_start_without_a_strong_signing_key(string key)
    {
        using var factory = AuthApi.Create("Host=unused", host => host.UseSetting("Jwt:SigningKey", key));

        var error = Should.Throw<InvalidOperationException>(() => factory.CreateClient());

        error.Message.ShouldContain("Jwt__SigningKey");
    }

    private WebApplicationFactory<Program> CreateApi() => AuthApi.Create(database.ConnectionString);

    private static string Token(
        string algorithm,
        string? key,
        TimeSpan? lifetime,
        string issuer = "academic-api",
        string audience = "academic-api")
    {
        static string Encode(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        static string Json(object value) => Encode(JsonSerializer.SerializeToUtf8Bytes(value));

        // User 1 is the seeded administrator.
        var claims = new Dictionary<string, object> { ["sub"] = "1", ["iss"] = issuer, ["aud"] = audience };
        if (lifetime is { } left)
        {
            claims["exp"] = DateTimeOffset.UtcNow.Add(left).ToUnixTimeSeconds();
        }

        var content = Json(new { alg = algorithm, typ = "JWT" }) + "." + Json(claims);

        if (key is null)
        {
            return content + ".";
        }

        Func<byte[], byte[], byte[]> sign = algorithm == "HS512" ? HMACSHA512.HashData : HMACSHA256.HashData;
        return content + "." + Encode(sign(Encoding.UTF8.GetBytes(key), Encoding.ASCII.GetBytes(content)));
    }

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        JsonDocument.Parse(await response.Content.ReadAsStringAsync())
            .RootElement.GetProperty("detail").GetString().ShouldBe(detail);
    }
}
