using System.Text.Json.Serialization;
using Academic.Application.Dashboard;

namespace Academic.Api.Controllers;

// The names on the wire are the ones of docs/CONTRATOS.yaml.

public sealed record StudentAverageResponse(
    [property: JsonPropertyName("idEstudiante")] int StudentId,
    [property: JsonPropertyName("nombre")] string Name,
    [property: JsonPropertyName("promedio")] decimal Average)
{
    public static StudentAverageResponse From(StudentAverage student) =>
        new(student.StudentId, student.Name, student.Average);
}

public sealed record DashboardResponse(
    [property: JsonPropertyName("totalEstudiantes")] int TotalStudents,
    [property: JsonPropertyName("totalProfesores")] int TotalTeachers,
    [property: JsonPropertyName("totalNotas")] int TotalGrades,
    [property: JsonPropertyName("promedioGeneral")] decimal? OverallAverage,
    [property: JsonPropertyName("mejores")] IReadOnlyList<StudentAverageResponse> Best,
    [property: JsonPropertyName("masBajos")] IReadOnlyList<StudentAverageResponse> Lowest)
{
    public static DashboardResponse From(DashboardSummary summary) => new(
        summary.TotalStudents,
        summary.TotalTeachers,
        summary.TotalGrades,
        summary.OverallAverage,
        [.. summary.Best.Select(StudentAverageResponse.From)],
        [.. summary.Lowest.Select(StudentAverageResponse.From)]);
}
