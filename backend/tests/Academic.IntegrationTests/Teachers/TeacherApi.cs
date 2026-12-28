using Academic.IntegrationTests.Auth;

namespace Academic.IntegrationTests.Teachers;

internal static class TeacherApi
{
    public const string Url = "/api/profesores";

    /// <summary>Gives a teacher an account, which no endpoint does yet.</summary>
    public static Task LinkUserAsync(this SeededDatabase database, int teacherId) => database.ExecuteAsync(
        $"""
        INSERT INTO "Usuario" (correo, "contrasenaHash", rol, "idProfesor")
        VALUES ('teacher{teacherId}@colegio.edu.co', 'unused', 'Profesor', {teacherId})
        """);

    /// <summary>Gives a teacher one grade for each of the first <paramref name="count"/> students.</summary>
    public static Task AddGradesAsync(this SeededDatabase database, int teacherId, int count) => database.ExecuteAsync(
        $"""
        INSERT INTO "Nota" (nombre, "idProfesor", "idEstudiante", valor)
        SELECT 'Quiz', {teacherId}, student, 3.0 FROM generate_series(1, {count}) AS student
        """);
}
