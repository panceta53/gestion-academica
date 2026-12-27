using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace Academic.IntegrationTests.Auth;

[Trait("HU", "BE-AUT-01")]
public sealed class LoginTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
{
    private const string InvalidCredentials = "Correo o contraseña incorrectos.";
    private const string TooManyAttempts = "Demasiados intentos. Espere un minuto e intente de nuevo.";

    public Task InitializeAsync() => database.ExecuteAsync("UPDATE \"Usuario\" SET activo = true");

    public Task DisposeAsync() => Task.CompletedTask;

    // Scenario 1 @RN-09
    [Fact]
    public async Task Valid_credentials_answer_a_protected_cookie_and_no_token_in_the_body()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        var response = await client.LoginAsync(AuthApi.Admin, AuthApi.Password);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cookie = AuthApi.SessionCookie(response);
        var attributes = cookie.ToLowerInvariant().Split("; ");
        attributes.ShouldContain("httponly");
        attributes.ShouldContain("secure");
        attributes.ShouldContain("samesite=strict");
        attributes.ShouldContain("path=/api");
        attributes.ShouldContain("max-age=3600");
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain(AuthApi.SessionToken(response));
        body.ShouldNotContain("$2");
        var session = JsonDocument.Parse(body).RootElement;
        session.GetProperty("expiraEn").GetDateTimeOffset()
            .ShouldBe(DateTimeOffset.UtcNow.AddMinutes(60), TimeSpan.FromMinutes(1));
        var user = session.GetProperty("usuario");
        user.EnumerateObject().Select(property => property.Name)
            .ShouldBe(["id", "correo", "rol", "idProfesor", "nombreProfesor"], ignoreOrder: true);
        user.GetProperty("correo").GetString().ShouldBe(AuthApi.Admin);
        user.GetProperty("rol").GetString().ShouldBe("Administrador");
        user.GetProperty("idProfesor").ValueKind.ShouldBe(JsonValueKind.Null);
        user.GetProperty("nombreProfesor").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task A_teacher_gets_the_linked_teacher_whatever_the_case_of_the_email()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        var response = await client.LoginAsync("  ANA@Colegio.edu.co ", AuthApi.Password);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("usuario");
        user.GetProperty("rol").GetString().ShouldBe("Profesor");
        user.GetProperty("idProfesor").GetInt32().ShouldBe(1);
        user.GetProperty("nombreProfesor").GetString().ShouldBe("Ana Torres");
    }

    [Theory]
    [InlineData("nobody@colegio.edu.co", AuthApi.Password, false)]
    [InlineData(AuthApi.Admin, "Wrong1234", false)]
    [InlineData(AuthApi.Teacher, AuthApi.Password, true)]
    public async Task Rejected_credentials_answer_the_same_401(string email, string password, bool deactivate)
    {
        if (deactivate)
        {
            await database.ExecuteAsync($"UPDATE \"Usuario\" SET activo = false WHERE correo = '{email}'");
        }

        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        var response = await client.LoginAsync(email, password);

        await ShouldBeProblemAsync(response, HttpStatusCode.Unauthorized, InvalidCredentials);
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    [Theory]
    [InlineData("", "", new[] { "correo", "contrasena" })]
    [InlineData(null, null, new[] { "correo", "contrasena" })]
    [InlineData(AuthApi.Admin, "", new[] { "contrasena" })]
    public async Task Empty_fields_answer_400_by_field(string? email, string? password, string[] fields)
    {
        await using var factory = AuthApi.Create("Host=unused");
        using var client = factory.CreateBrowser();

        var response = await client.LoginAsync(email, password);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("errors");
        errors.EnumerateObject().Select(error => error.Name).ShouldBe(fields, ignoreOrder: true);
    }

    [Theory]
    [InlineData("admin\0@colegio.edu.co", AuthApi.Password, "correo")]
    [InlineData("admin@colegio\u0007.edu.co", AuthApi.Password, "correo")]
    [InlineData("{255}", AuthApi.Password, "correo")]
    [InlineData(AuthApi.Admin, "{65}", "contrasena")]
    public async Task Values_that_no_account_can_have_answer_400_by_field(string email, string password, string field)
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        var response = await client.LoginAsync(
            email.Replace("{255}", new string('a', 255)), password.Replace("{65}", new string('a', 65)));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("errors");
        errors.EnumerateObject().Select(error => error.Name).ShouldBe([field]);
    }

    // The limits are inclusive: these reach the credential check.
    [Fact]
    public async Task The_longest_allowed_values_are_still_checked()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        var response = await client.LoginAsync(new string('a', 254), new string('a', 64), "203.0.113.30");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // A real server: the test server does not enforce body size limits.
    [Fact]
    public async Task A_body_over_4_KB_is_rejected_as_too_large()
    {
        await using var factory = AuthApi.Create("Host=unused");
        factory.UseKestrel(0);
        factory.StartServer();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");

        var response = await client.LoginAsync(AuthApi.Admin, new string('a', 5000));

        await ShouldBeProblemTitleAsync(response, HttpStatusCode.RequestEntityTooLarge, "La solicitud es demasiado grande.");
    }

    // Scenario 3 @RN-12
    [Fact]
    public async Task The_sixth_attempt_after_five_failures_is_rejected_even_with_the_right_password()
    {
        var clock = new ManualClock();
        await using var factory = AuthApi.Create(database.ConnectionString, host => host
            .ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var client = factory.CreateBrowser();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            (await client.LoginAsync(AuthApi.Admin, "Wrong1234", "203.0.113.1"))
                .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        var blocked = await client.LoginAsync(AuthApi.Admin, AuthApi.Password, "203.0.113.1");
        var otherOrigin = await client.LoginAsync(AuthApi.Admin, AuthApi.Password, "203.0.113.2");
        clock.Advance(TimeSpan.FromSeconds(61));
        var later = await client.LoginAsync(AuthApi.Admin, AuthApi.Password, "203.0.113.1");

        await ShouldBeProblemAsync(blocked, HttpStatusCode.TooManyRequests, TooManyAttempts);
        blocked.Headers.Contains("Set-Cookie").ShouldBeFalse();
        otherOrigin.StatusCode.ShouldBe(HttpStatusCode.OK);
        later.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Simultaneous_attempts_cannot_get_past_the_limit()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        var responses = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => client.LoginAsync(AuthApi.Admin, "Wrong1234", "203.0.113.3")));

        responses.Count(response => response.StatusCode == HttpStatusCode.Unauthorized).ShouldBe(5);
        responses.Count(response => response.StatusCode == HttpStatusCode.TooManyRequests).ShouldBe(7);
    }

    [Fact]
    public async Task Simultaneous_right_logins_from_one_origin_all_succeed()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        var responses = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => client.LoginAsync(AuthApi.Admin, AuthApi.Password, "203.0.113.5")));

        responses.Select(response => response.StatusCode).ShouldAllBe(status => status == HttpStatusCode.OK);
    }

    [Theory]
    // One /64 is what a single subscriber gets, so it is one origin.
    [InlineData("2001:db8:1:2:ffff:ffff:ffff:9", HttpStatusCode.TooManyRequests)]
    [InlineData("2001:db8:1:3::1", HttpStatusCode.Unauthorized)]
    public async Task IPv6_origins_are_counted_by_their_64_bit_prefix(string sixth, HttpStatusCode expected)
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await client.LoginAsync(AuthApi.Admin, "Wrong1234", $"2001:db8:1:2::{attempt + 1}");
        }

        var response = await client.LoginAsync(AuthApi.Admin, "Wrong1234", sixth);

        response.StatusCode.ShouldBe(expected);
    }

    [Fact]
    public async Task Successful_logins_are_not_counted_as_failures()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        for (var attempt = 0; attempt < 7; attempt++)
        {
            (await client.LoginAsync(AuthApi.Admin, AuthApi.Password, "203.0.113.4"))
                .StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Theory]
    // The proxy is trusted: each forwarded client has its own count.
    [InlineData("127.0.0.1", HttpStatusCode.Unauthorized)]
    // Anyone else could forge the header to start a new count, so it is ignored.
    [InlineData("198.51.100.7", HttpStatusCode.TooManyRequests)]
    public async Task The_forwarded_origin_only_counts_when_it_comes_from_the_trusted_proxy(
        string connection, HttpStatusCode expected)
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await client.LoginAsync(AuthApi.Admin, "Wrong1234", connection, forwardedFor: "203.0.113.10");
        }

        var response = await client.LoginAsync(AuthApi.Admin, "Wrong1234", connection, forwardedFor: "203.0.113.11");

        response.StatusCode.ShouldBe(expected);
    }

    [Fact]
    public async Task The_trusted_proxy_is_configurable()
    {
        await using var factory = AuthApi.Create(database.ConnectionString, host => host
            .UseSetting("ForwardedHeaders:TrustedNetworks:0", "172.16.0.0/12"));
        using var client = factory.CreateBrowser();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await client.LoginAsync(AuthApi.Admin, "Wrong1234", "172.18.0.5", forwardedFor: "203.0.113.20");
        }

        var response = await client.LoginAsync(AuthApi.Admin, "Wrong1234", "172.18.0.5", forwardedFor: "203.0.113.21");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Neither_the_password_nor_the_token_is_written_to_the_logs()
    {
        using var logs = new CapturingLoggerProvider();
        await using var factory = AuthApi.Create(database.ConnectionString, host => host
            .ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs))
            .UseSetting("Logging:LogLevel:Default", "Trace")
            .UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Trace"));
        using var client = factory.CreateBrowser();

        var token = await client.SignInAsync(AuthApi.Admin);
        await client.SendWithSessionAsync(HttpMethod.Get, "/api/auth/me", token);
        await client.LoginAsync(AuthApi.Admin, "Wrong1234");

        var written = logs.Text;
        written.ShouldContain("/api/auth/login");
        written.ShouldNotContain(AuthApi.Password);
        written.ShouldNotContain("Wrong1234");
        written.ShouldNotContain(token);
        written.ShouldNotContain("$2b$");
    }

    private static async Task ShouldBeProblemTitleAsync(HttpResponseMessage response, HttpStatusCode status, string title)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        JsonDocument.Parse(await response.Content.ReadAsStringAsync())
            .RootElement.GetProperty("title").GetString().ShouldBe(title);
    }

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        JsonDocument.Parse(await response.Content.ReadAsStringAsync())
            .RootElement.GetProperty("detail").GetString().ShouldBe(detail);
    }
}

internal sealed class ManualClock : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan time) => _now += time;
}

internal sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _entries = new();

    public string Text => string.Join('\n', _entries);

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        _entries.Enqueue($"{formatter(state, exception)} {exception}");

    public void Dispose()
    {
    }
}
