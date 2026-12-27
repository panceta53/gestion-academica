using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace Academic.IntegrationTests.Auth;

/// <summary>
/// A database loaded with the demo users of <c>database/seed.sql</c>.
/// </summary>
public sealed class SeededDatabase : IAsyncLifetime
{
    private readonly DatabaseFixture _database = new();

    public string ConnectionString => _database.ConnectionString;

    public async Task InitializeAsync()
    {
        await _database.InitializeAsync();
        await ExecuteAsync(await File.ReadAllTextAsync(FindScript("seed.sql")));
    }

    public Task DisposeAsync() => _database.DisposeAsync();

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = await _database.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static string FindScript(string name)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "database", name);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"database/{name} was not found.");
    }
}

internal static class AuthApi
{
    public const string Admin = "admin@colegio.edu.co";
    public const string Teacher = "ana@colegio.edu.co";

    // Published demo password of the seed data.
    public const string Password = "Demo1234";

    private const string RemoteIpHeader = "X-Test-Remote-Ip";

    public static WebApplicationFactory<Program> Create(
        string connectionString, Action<IWebHostBuilder>? configure = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:Academic", connectionString);
            host.ConfigureTestServices(services => services
                .AddSingleton<IStartupFilter, RemoteIpFilter>()
                .AddSingleton<WriteCounter>()
                .AddControllers()
                .AddApplicationPart(typeof(SecuredController).Assembly));
            configure?.Invoke(host);
        });

    /// <summary>
    /// A client that keeps no cookies, so each request states the session it carries.
    /// </summary>
    public static HttpClient CreateBrowser(this WebApplicationFactory<Program> factory, bool csrfHeader = true)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });
        if (csrfHeader)
        {
            client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        }

        return client;
    }

    public static async Task<HttpResponseMessage> LoginAsync(
        this HttpClient client,
        string? email,
        string? password,
        string remoteIp = "127.0.0.1",
        string? forwardedFor = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { correo = email, contrasena = password }),
        };
        request.Headers.Add(RemoteIpHeader, remoteIp);
        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> SendWithSessionAsync(
        this HttpClient client, HttpMethod method, string url, string? token)
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            request.Headers.Add("Cookie", $"sesion={token}");
        }

        return await client.SendAsync(request);
    }

    public static async Task<string> SignInAsync(this HttpClient client, string email)
    {
        var response = await client.LoginAsync(email, Password);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return SessionToken(response);
    }

    public static string SessionCookie(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(cookie => cookie.StartsWith("sesion=", StringComparison.Ordinal));

    public static string SessionToken(HttpResponseMessage response) =>
        SessionCookie(response).Split(';')[0]["sesion=".Length..];

    private sealed class RemoteIpFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(
                    context.Request.Headers.TryGetValue(RemoteIpHeader, out var address) ? address.ToString() : "127.0.0.1");
                return following(context);
            });
            next(app);
        };
    }
}
