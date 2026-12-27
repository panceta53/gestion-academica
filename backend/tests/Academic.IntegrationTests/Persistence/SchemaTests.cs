using Npgsql;
using Shouldly;

namespace Academic.IntegrationTests.Persistence;

[Collection(DatabaseCollection.Name)]
[Trait("HU", "BE-BASE-02")]
public class SchemaTests(DatabaseFixture database)
{
    private const string Seed = """
        INSERT INTO "Estudiante" (id, nombre) OVERRIDING SYSTEM VALUE VALUES (1001, 'Carlos Ruiz');
        INSERT INTO "Profesor" (id, nombre) OVERRIDING SYSTEM VALUE VALUES (1001, 'Ana Torres');
        INSERT INTO "Nota" (nombre, "idProfesor", "idEstudiante", valor) VALUES ('Parcial 1', 1001, 1001, 4.00);
        """;

    [Theory]
    [InlineData("Estudiante", "id,nombre")]
    [InlineData("Profesor", "id,nombre")]
    [InlineData("Nota", "id,idEstudiante,idProfesor,nombre,valor")]
    [InlineData("Usuario", "activo,contrasenaHash,correo,id,idProfesor,rol")]
    public async Task Tables_use_the_names_from_the_statement(string table, string columns)
    {
        await using var connection = await database.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT column_name FROM information_schema.columns WHERE table_name = $1", connection)
        {
            Parameters = { new() { Value = table } },
        };

        var actual = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            actual.Add(reader.GetString(0));
        }

        actual.Order(StringComparer.Ordinal).ShouldBe(columns.Split(','));
    }

    // Scenario 1 @RN-04
    [Fact]
    public Task Rejects_a_grade_for_a_missing_student() => ShouldFailWith(
        PostgresErrorCodes.ForeignKeyViolation,
        """INSERT INTO "Nota" (nombre, "idProfesor", "idEstudiante", valor) VALUES ('Quiz', 1001, 9999, 3.00)""");

    // Scenario 2 @RN-06
    [Fact]
    public Task Rejects_a_duplicated_grade_name_ignoring_case() => ShouldFailWith(
        PostgresErrorCodes.UniqueViolation,
        """INSERT INTO "Nota" (nombre, "idProfesor", "idEstudiante", valor) VALUES ('parcial 1', 1001, 1001, 3.00)""");

    // Scenario 3 @RN-05
    [Theory]
    [InlineData("""DELETE FROM "Estudiante" WHERE id = 1001""")]
    [InlineData("""DELETE FROM "Profesor" WHERE id = 1001""")]
    public Task Does_not_delete_in_cascade(string sql) => ShouldFailWith(PostgresErrorCodes.ForeignKeyViolation, sql);

    // @RN-03
    [Theory]
    [InlineData("-0.01")]
    [InlineData("5.01")]
    public Task Rejects_a_grade_value_out_of_range(string value) => ShouldFailWith(
        PostgresErrorCodes.CheckViolation,
        $"""INSERT INTO "Nota" (nombre, "idProfesor", "idEstudiante", valor) VALUES ('Quiz', 1001, 1001, {value})""");

    [Theory]
    [InlineData("'Profesor', NULL")]
    [InlineData("'Administrador', 1001")]
    [InlineData("'Invitado', NULL")]
    public Task Rejects_an_inconsistent_user_role(string roleAndTeacher) => ShouldFailWith(
        PostgresErrorCodes.CheckViolation,
        $"""INSERT INTO "Usuario" (correo, "contrasenaHash", rol, "idProfesor") VALUES ('x@colegio.edu.co', 'hash', {roleAndTeacher})""");

    [Fact]
    public Task Rejects_an_email_with_uppercase_letters() => ShouldFailWith(
        PostgresErrorCodes.CheckViolation,
        """INSERT INTO "Usuario" (correo, "contrasenaHash", rol) VALUES ('Admin@colegio.edu.co', 'hash', 'Administrador')""");

    private async Task ShouldFailWith(string sqlState, string sql)
    {
        await using var connection = await database.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await new NpgsqlCommand(Seed, connection, transaction).ExecuteNonQueryAsync();

        var exception = await Should.ThrowAsync<PostgresException>(
            () => new NpgsqlCommand(sql, connection, transaction).ExecuteNonQueryAsync());

        exception.SqlState.ShouldBe(sqlState);
    }
}
