using System.Net;
using System.Text.Json;
using Academic.IntegrationTests.Auth;
using Academic.IntegrationTests.Grades;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Academic.IntegrationTests.Dashboard;

// The seed has 30 students and 2 teachers. Each test writes the grades it needs.
[Trait("HU", "BE-PAN-01")]
public sealed class DashboardTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
{
    private const string Url = "/api/panel";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _admin = null!;
    private string _ana = null!;

    public async Task InitializeAsync()
    {
        await database.ExecuteAsync("""DELETE FROM "Nota" """);
        _factory = AuthApi.Create(database.ConnectionString);
        _client = _factory.CreateBrowser();
        _admin = await _client.SignInAsync(AuthApi.Admin);
        _ana = await _client.SignInAsync(AuthApi.Teacher);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task The_administrator_gets_the_totals_and_the_average_of_every_grade()
    {
        await GradesAsync((GradeApi.Ana, 1, 4m), (GradeApi.Ana, 1, 3m), (GradeApi.Luis, 2, 1m));

        var summary = await SummaryAsync(_admin);

        summary.EnumerateObject().Select(property => property.Name).ShouldBe(
            ["totalEstudiantes", "totalProfesores", "totalNotas", "promedioGeneral", "mejores", "masBajos"],
            ignoreOrder: true);
        summary.GetProperty("totalEstudiantes").GetInt32().ShouldBe(30);
        summary.GetProperty("totalProfesores").GetInt32().ShouldBe(2);
        summary.GetProperty("totalNotas").GetInt32().ShouldBe(3);
        // The average of the grades, not of the averages of the students.
        summary.GetProperty("promedioGeneral").GetDecimal().ShouldBe(2.67m);
    }

    // Scenario 1 @RN-07
    [Fact]
    public async Task A_teacher_gets_figures_of_their_own_grades_only()
    {
        await GradesAsync((GradeApi.Ana, 1, 4m), (GradeApi.Ana, 1, 3m), (GradeApi.Luis, 1, 0m), (GradeApi.Luis, 2, 5m));

        var summary = await SummaryAsync(_ana);

        summary.GetProperty("promedioGeneral").GetDecimal().ShouldBe(3.50m);
        summary.GetProperty("totalNotas").GetInt32().ShouldBe(2);
        summary.GetProperty("totalEstudiantes").GetInt32().ShouldBe(30);
        summary.GetProperty("totalProfesores").GetInt32().ShouldBe(2);
        foreach (var list in new[] { "mejores", "masBajos" })
        {
            Averages(summary, list).ShouldBe([(1, "Carlos Ruiz", 3.50m)]);
        }
    }

    // Scenario 2 @RN-07
    [Fact]
    public async Task Without_grades_the_average_is_null_and_the_lists_are_empty()
    {
        var summary = await SummaryAsync(_admin);

        summary.GetProperty("totalNotas").GetInt32().ShouldBe(0);
        summary.GetProperty("promedioGeneral").ValueKind.ShouldBe(JsonValueKind.Null);
        summary.GetProperty("mejores").GetArrayLength().ShouldBe(0);
        summary.GetProperty("masBajos").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Each_list_has_five_students_and_equal_averages_go_by_name()
    {
        // 3 Pedro Díaz, 4 Laura Gómez and 5 Andrés Muñoz share 3.00: 3.004 rounds to it too.
        await GradesAsync(
            (GradeApi.Ana, 1, 5m),
            (GradeApi.Ana, 2, 4m),
            (GradeApi.Ana, 3, 3m),
            (GradeApi.Ana, 4, 3m),
            (GradeApi.Ana, 5, 3m), (GradeApi.Ana, 5, 3m), (GradeApi.Ana, 5, 3m), (GradeApi.Ana, 5, 3m), (GradeApi.Ana, 5, 3.02m),
            (GradeApi.Ana, 6, 2m), (GradeApi.Ana, 6, 2.01m),
            (GradeApi.Ana, 7, 1m));

        var summary = await SummaryAsync(_admin);

        // Students 8 to 30 have no grades and appear in neither list.
        Averages(summary, "mejores").ShouldBe([
            (1, "Carlos Ruiz", 5m),
            (2, "María Peña", 4m),
            (5, "Andrés Muñoz", 3m),
            (4, "Laura Gómez", 3m),
            (3, "Pedro Díaz", 3m),
        ]);
        // 2.005 rounds to 2.01.
        Averages(summary, "masBajos").ShouldBe([
            (7, "Julián Rojas", 1m),
            (6, "Sofía Cárdenas", 2.01m),
            (5, "Andrés Muñoz", 3m),
            (4, "Laura Gómez", 3m),
            (3, "Pedro Díaz", 3m),
        ]);
    }

    [Fact]
    public async Task Without_a_session_the_summary_answers_401()
    {
        var response = await _client.GetAsync(Url);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static IEnumerable<(int Id, string Name, decimal Average)> Averages(JsonElement summary, string list) =>
        [.. summary.GetProperty(list).EnumerateArray().Select(item => (
            item.GetProperty("idEstudiante").GetInt32(),
            item.GetProperty("nombre").GetString()!,
            item.GetProperty("promedio").GetDecimal()))];

    private Task GradesAsync(params (int Teacher, int Student, decimal Value)[] grades) =>
        database.ExecuteAsync(
            """INSERT INTO "Nota" (nombre, "idProfesor", "idEstudiante", valor) VALUES """
            + string.Join(",", grades.Select((grade, index) => FormattableString.Invariant(
                $"('Nota {index}', {grade.Teacher}, {grade.Student}, {grade.Value})"))));

    private async Task<JsonElement> SummaryAsync(string token) =>
        await (await _client.SendJsonAsync(HttpMethod.Get, Url, token)).ReadJsonAsync(HttpStatusCode.OK);
}
