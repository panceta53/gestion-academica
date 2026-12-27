using Npgsql;
using Shouldly;

namespace Academic.IntegrationTests.Persistence;

[Trait("HU", "BE-BASE-02")]
public sealed class SeedScriptTests : IAsyncLifetime
{
    private readonly DatabaseFixture _database = new();

    public Task InitializeAsync() => _database.InitializeAsync();

    public Task DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task Seed_can_run_twice_without_duplicating_data()
    {
        var script = await File.ReadAllTextAsync(FindScript("seed.sql"));
        await using var connection = await _database.OpenAsync();

        await new NpgsqlCommand(script, connection).ExecuteNonQueryAsync();
        await new NpgsqlCommand(script, connection).ExecuteNonQueryAsync();

        (await Count(connection, "Estudiante")).ShouldBe(30);
        (await Count(connection, "Profesor")).ShouldBe(2);
        (await Count(connection, "Nota")).ShouldBe(120);
        (await Count(connection, "Usuario")).ShouldBe(3);
    }

    [Fact]
    public async Task Seed_leaves_a_database_with_existing_data_untouched()
    {
        var script = await File.ReadAllTextAsync(FindScript("seed.sql"));
        await using var connection = await _database.OpenAsync();
        await new NpgsqlCommand(
            """
            INSERT INTO "Estudiante" (nombre) VALUES ('Existing Student');
            INSERT INTO "Profesor" (nombre) VALUES ('Existing Teacher');
            """,
            connection).ExecuteNonQueryAsync();

        await new NpgsqlCommand(script, connection).ExecuteNonQueryAsync();

        (await Count(connection, "Estudiante")).ShouldBe(1);
        (await Count(connection, "Profesor")).ShouldBe(1);
        (await Count(connection, "Nota")).ShouldBe(0);
        (await Count(connection, "Usuario")).ShouldBe(0);
    }

    [Fact]
    public async Task Scripts_keep_accented_names_when_the_client_is_not_utf8()
    {
        await using var connection = await _database.OpenAsync();
        await new NpgsqlCommand("CREATE DATABASE scripted", connection).ExecuteNonQueryAsync();

        // WIN1252 is what psql picks on a Spanish or English Windows.
        await _database.RunWithPsqlAsync(FindScript("schema.sql"), "scripted", "WIN1252");
        await _database.RunWithPsqlAsync(FindScript("seed.sql"), "scripted", "WIN1252");

        await connection.ChangeDatabaseAsync("scripted");
        var name = await new NpgsqlCommand("SELECT nombre FROM \"Estudiante\" WHERE id = 2", connection)
            .ExecuteScalarAsync();
        name.ShouldBe("María Peña");
    }

    private static async Task<long> Count(NpgsqlConnection connection, string table) =>
        (long)(await new NpgsqlCommand($"SELECT count(*) FROM \"{table}\"", connection).ExecuteScalarAsync())!;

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
