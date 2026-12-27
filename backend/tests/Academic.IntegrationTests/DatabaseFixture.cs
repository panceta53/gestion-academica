using Academic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Academic.IntegrationTests;

public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();

    public AcademicDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AcademicDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    /// <summary>
    /// Runs a script the way a person does: with psql, whose client encoding comes from the operating system.
    /// </summary>
    public async Task RunWithPsqlAsync(string scriptPath, string database, string clientEncoding)
    {
        var target = $"/tmp/{Path.GetFileName(scriptPath)}";
        await _container.CopyAsync(await File.ReadAllBytesAsync(scriptPath), target);
        var user = new NpgsqlConnectionStringBuilder(ConnectionString).Username;

        var result = await _container.ExecAsync(
            ["env", $"PGCLIENTENCODING={clientEncoding}", "psql", "-v", "ON_ERROR_STOP=1", "-U", user!, "-d", database, "-f", target]);

        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"psql failed: {result.Stderr}");
        }
    }
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "database";
}
