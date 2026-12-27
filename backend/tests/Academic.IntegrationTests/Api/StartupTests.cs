using System.Net;
using System.Net.Sockets;
using Academic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;
using Testcontainers.PostgreSql;

namespace Academic.IntegrationTests.Api;

public class StartupTests
{
    [Fact]
    [Trait("HU", "BE-BASE-01")]
    public void Api_does_not_start_without_a_connection_string()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:Academic", " "));

        var error = Should.Throw<InvalidOperationException>(() => factory.CreateClient());

        error.Message.ShouldContain("ConnectionStrings__Academic");
    }

    [Fact]
    [Trait("HU", "BE-BASE-02")]
    public async Task Api_waits_for_the_database_before_migrating()
    {
        await using var container = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await container.StartAsync();
        await using var database = new LateDatabase(container.GetConnectionString(), TimeSpan.FromSeconds(3));
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Academic", database.ConnectionString)
            .UseSetting("Database:MigrateOnStartup", "true"));

        using var client = factory.CreateClient();

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AcademicDbContext>();
        (await context.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
    }

    /// <summary>
    /// A port in front of the database that refuses connections until the delay has passed.
    /// </summary>
    private sealed class LateDatabase : IAsyncDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly Task _relay;

        public LateDatabase(string connectionString, TimeSpan delay)
        {
            var target = new NpgsqlConnectionStringBuilder(connectionString);
            var port = FreePort();
            ConnectionString = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Host = IPAddress.Loopback.ToString(),
                Port = port,
            }.ConnectionString;
            _relay = RelayAsync(port, target.Host!, target.Port, delay);
        }

        public string ConnectionString { get; }

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            await _relay.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            _stop.Dispose();
        }

        private static int FreePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }

        private async Task RelayAsync(int port, string host, int targetPort, TimeSpan delay)
        {
            await Task.Delay(delay, _stop.Token).ConfigureAwait(false);
            using var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync(_stop.Token).ConfigureAwait(false);
                _ = ForwardAsync(client, host, targetPort);
            }
        }

        private async Task ForwardAsync(TcpClient client, string host, int port)
        {
            using (client)
            using (var server = new TcpClient())
            {
                await server.ConnectAsync(host, port, _stop.Token).ConfigureAwait(false);
                await Task.WhenAny(
                    client.GetStream().CopyToAsync(server.GetStream(), _stop.Token),
                    server.GetStream().CopyToAsync(client.GetStream(), _stop.Token)).ConfigureAwait(false);
            }
        }
    }
}
