using System.Net;
using System.Text;
using System.Text.Json;
using Academic.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Academic.IntegrationTests.Grades;

[Trait("HU", "BE-NOT-02")]
public sealed class GradeWriteTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
{
    private const string NameMessage = "El nombre debe tener entre 3 y 100 caracteres.";
    private const string ValueMessage = "El valor debe estar entre 0.00 y 5.00.";
    private const string StudentMessage = "Seleccione un estudiante.";
    private const string TeacherMessage = "Seleccione un profesor.";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _admin = null!;
    private string _ana = null!;

    public async Task InitializeAsync()
    {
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

    // @RN-03
    [Theory]
    [InlineData("0.00", true)]
    [InlineData("5.00", true)]
    [InlineData("3.5", true)]
    [InlineData("4.100", true)]
    [InlineData("5.01", false)]
    [InlineData("-0.01", false)]
    [InlineData("3.999", false)]
    [InlineData("4.9999999999999999999999", false)]
    [InlineData("null", false)]
    public async Task The_value_is_from_0_to_5_with_at_most_two_decimals(string value, bool accepted)
    {
        var name = $"Límite {value}";

        // The raw text, so that no floating point number is involved on the way.
        var response = await PostRawAsync(
            $$"""{"nombre":"{{name}}","idEstudiante":1,"idProfesor":1,"valor":{{value}}}""");

        if (accepted)
        {
            var created = await response.ReadJsonAsync(HttpStatusCode.Created);
            created.GetProperty("valor").GetDecimal()
                .ShouldBe(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture));
        }
        else
        {
            await response.ShouldBeFieldErrorAsync("valor", ValueMessage);
            (await CountAsync($"?busqueda={Uri.EscapeDataString(name)}")).ShouldBe(0);
        }
    }

    [Fact]
    public async Task Creating_answers_201_with_the_location_and_both_names()
    {
        var response = await CreateAsync(_admin, "  Quiz inicial ", student: 2, teacher: GradeApi.Luis, value: 3.25m);

        var created = await response.ReadJsonAsync(HttpStatusCode.Created);
        created.GetProperty("nombre").GetString().ShouldBe("Quiz inicial");
        created.GetProperty("nombreEstudiante").GetString().ShouldBe("María Peña");
        created.GetProperty("nombreProfesor").GetString().ShouldBe("Luis Mora");
        response.Headers.Location.ShouldNotBeNull().AbsolutePath
            .ShouldBe($"{GradeApi.Url}/{created.GetProperty("id").GetInt32()}");
    }

    // Row 3 of the decision table: the teacher of the session.
    [Theory]
    [InlineData(null)]
    [InlineData(GradeApi.Ana)]
    public async Task A_grade_created_by_a_teacher_is_theirs(int? sent)
    {
        var response = await CreateAsync(_ana, $"Propia {sent ?? 0}", teacher: sent);

        (await response.ReadJsonAsync(HttpStatusCode.Created)).GetProperty("idProfesor").GetInt32()
            .ShouldBe(GradeApi.Ana);
    }

    // Scenario 3 @RN-07
    [Theory]
    [InlineData(GradeApi.Luis)]
    [InlineData(999999)]
    public async Task A_teacher_cannot_create_in_the_name_of_another(int teacher)
    {
        var before = await CountAsync();

        var response = await CreateAsync(_ana, $"Suplantada {teacher}", teacher: teacher);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, GradeApi.Forbidden);
        (await CountAsync()).ShouldBe(before);
    }

    // Row 2 of the decision table.
    [Theory]
    [InlineData(null)]
    [InlineData(999999)]
    public async Task The_administrator_has_to_name_an_existing_teacher(int? teacher)
    {
        var response = await CreateAsync(_admin, "Sin profesor", teacher: teacher);

        await response.ShouldBeFieldErrorAsync("idProfesor", TeacherMessage);
    }

    // Scenario 4 @RN-02 @RN-04
    [Fact]
    public async Task A_short_name_and_a_missing_student_are_reported_together()
    {
        var before = await CountAsync();

        var response = await CreateAsync(_admin, "P1", student: 9999, teacher: GradeApi.Ana);

        var errors = (await response.ReadJsonAsync(HttpStatusCode.BadRequest)).GetProperty("errors");
        errors.EnumerateObject().Select(property => property.Name)
            .ShouldBe(["nombre", "idEstudiante"], ignoreOrder: true);
        errors.GetProperty("nombre")[0].GetString().ShouldBe(NameMessage);
        errors.GetProperty("idEstudiante")[0].GetString().ShouldBe(StudentMessage);
        (await CountAsync()).ShouldBe(before);
    }

    [Fact]
    public async Task The_name_has_from_3_to_100_characters()
    {
        (await CreateAsync(_ana, " Uno ")).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await CreateAsync(_ana, new string('ñ', 100))).StatusCode.ShouldBe(HttpStatusCode.Created);
        await (await CreateAsync(_ana, new string('a', 101))).ShouldBeFieldErrorAsync("nombre", NameMessage);
        await (await CreateAsync(_ana, "Par\0cial")).ShouldBeFieldErrorAsync("nombre", "El nombre no es válido.");
    }

    // @RN-06
    [Fact]
    public async Task The_same_name_for_the_same_student_and_teacher_is_a_conflict_ignoring_case_and_spaces()
    {
        var response = await CreateAsync(_ana, "  PARCIAL 1 ", student: 1);

        await response.ShouldBeProblemAsync(
            HttpStatusCode.Conflict, "Ya existe la nota \"PARCIAL 1\" para este estudiante y profesor.");
    }

    [Fact]
    public async Task Editing_onto_the_name_of_another_grade_is_a_conflict_but_keeping_its_own_is_not()
    {
        var id = await NewGradeAsync("Recuperación");

        var same = await UpdateAsync(_ana, id, "RECUPERACIÓN", value: 2m);
        var duplicate = await UpdateAsync(_ana, id, "Parcial 2", value: 2m);

        (await same.ReadJsonAsync(HttpStatusCode.OK)).GetProperty("valor").GetDecimal().ShouldBe(2m);
        await duplicate.ShouldBeProblemAsync(
            HttpStatusCode.Conflict, "Ya existe la nota \"Parcial 2\" para este estudiante y profesor.");
        (await ReadAsync(id)).GetProperty("nombre").GetString().ShouldBe("RECUPERACIÓN");
    }

    // Scenario 2 @RN-06
    [Fact]
    public async Task Two_equal_grades_at_once_leave_one_created_and_one_conflict()
    {
        for (var round = 0; round < 5; round++)
        {
            var name = $"Simultánea {round}";

            var responses = await Task.WhenAll(CreateAsync(_ana, name), CreateAsync(_ana, name));

            responses.Select(response => response.StatusCode)
                .ShouldBe([HttpStatusCode.Created, HttpStatusCode.Conflict], ignoreOrder: true);
            (await CountAsync($"?busqueda={Uri.EscapeDataString(name)}")).ShouldBe(1);
        }
    }

    [Fact]
    public async Task The_administrator_edits_every_field()
    {
        var id = await NewGradeAsync("Por reasignar");

        var response = await UpdateAsync(
            _admin, id, "Reasignada", student: 3, teacher: GradeApi.Luis, value: 1.75m);

        var updated = await response.ReadJsonAsync(HttpStatusCode.OK);
        updated.GetProperty("nombre").GetString().ShouldBe("Reasignada");
        updated.GetProperty("idEstudiante").GetInt32().ShouldBe(3);
        updated.GetProperty("nombreProfesor").GetString().ShouldBe("Luis Mora");
        updated.GetProperty("valor").GetDecimal().ShouldBe(1.75m);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(GradeApi.Ana)]
    [InlineData(GradeApi.Luis)]
    public async Task A_teacher_cannot_edit_a_grade_of_another_teacher(int? sent)
    {
        var id = await NewGradeAsync($"De Luis {sent ?? 0}", teacher: GradeApi.Luis);

        var response = await UpdateAsync(_ana, id, "Alterada", teacher: sent, value: 5m);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, GradeApi.Forbidden);
        var stored = await ReadAsync(id);
        stored.GetProperty("nombre").GetString().ShouldBe($"De Luis {sent ?? 0}");
        stored.GetProperty("idProfesor").GetInt32().ShouldBe(GradeApi.Luis);
        stored.GetProperty("valor").GetDecimal().ShouldBe(4m);
    }

    // The ownership is checked before the fields, so nothing is learnt about a grade of someone else.
    [Fact]
    public async Task A_grade_of_another_teacher_is_forbidden_even_with_invalid_fields()
    {
        var id = await NewGradeAsync("Ajena inválida", teacher: GradeApi.Luis);

        var response = await UpdateAsync(_ana, id, "x", student: 9999, value: 9m);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, GradeApi.Forbidden);
    }

    [Fact]
    public async Task A_teacher_cannot_give_a_grade_of_theirs_to_another_teacher()
    {
        var id = await NewGradeAsync("No se regala");

        var response = await UpdateAsync(_ana, id, "No se regala", teacher: GradeApi.Luis);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, GradeApi.Forbidden);
        (await ReadAsync(id)).GetProperty("idProfesor").GetInt32().ShouldBe(GradeApi.Ana);
    }

    [Fact]
    public async Task A_teacher_cannot_delete_a_grade_of_another_teacher()
    {
        var id = await NewGradeAsync("No se borra", teacher: GradeApi.Luis);

        var response = await DeleteAsync(_ana, id);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, GradeApi.Forbidden);
        (await ReadAsync(id)).GetProperty("nombre").GetString().ShouldBe("No se borra");
    }

    // @RN-10
    [Fact]
    public async Task A_teacher_deletes_a_grade_of_theirs_answering_204_and_then_404()
    {
        var id = await NewGradeAsync("Para borrar");

        var deleted = await DeleteAsync(_ana, id);
        var again = await DeleteAsync(_ana, id);
        var edited = await UpdateAsync(_ana, id, "Fantasma");

        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await again.ShouldBeProblemAsync(HttpStatusCode.NotFound, GradeApi.Missing);
        await edited.ShouldBeProblemAsync(HttpStatusCode.NotFound, GradeApi.Missing);
    }

    [Theory]
    [InlineData("POST", "")]
    [InlineData("PUT", "/1")]
    [InlineData("DELETE", "/1")]
    public async Task Writing_without_a_session_answers_401(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), GradeApi.Url + path);

        var response = await _client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private Task<HttpResponseMessage> CreateAsync(
        string token, string name, int student = 1, int? teacher = null, decimal value = 4m) =>
        _client.SendJsonAsync(
            HttpMethod.Post, GradeApi.Url, token,
            new { nombre = name, idEstudiante = student, idProfesor = teacher, valor = value });

    private Task<HttpResponseMessage> UpdateAsync(
        string token, int id, string name, int student = 1, int? teacher = null, decimal value = 4m) =>
        _client.SendJsonAsync(
            HttpMethod.Put, $"{GradeApi.Url}/{id}", token,
            new
            {
                nombre = name,
                idEstudiante = student,
                // The administrator has to send the teacher.
                idProfesor = teacher,
                valor = value,
            });

    private Task<HttpResponseMessage> DeleteAsync(string token, int id) =>
        _client.SendJsonAsync(HttpMethod.Delete, $"{GradeApi.Url}/{id}", token);

    private async Task<HttpResponseMessage> PostRawAsync(string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, GradeApi.Url);
        request.Headers.Add("Cookie", $"sesion={_admin}");
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        return await _client.SendAsync(request);
    }

    private async Task<int> NewGradeAsync(string name, int teacher = GradeApi.Ana) =>
        (await (await CreateAsync(_admin, name, teacher: teacher)).ReadJsonAsync(HttpStatusCode.Created))
        .GetProperty("id").GetInt32();

    private async Task<JsonElement> ReadAsync(int id) =>
        await (await _client.SendJsonAsync(HttpMethod.Get, $"{GradeApi.Url}/{id}", _admin))
            .ReadJsonAsync(HttpStatusCode.OK);

    private async Task<int> CountAsync(string query = "") =>
        (await (await _client.SendJsonAsync(HttpMethod.Get, GradeApi.Url + query, _admin))
            .ReadJsonAsync(HttpStatusCode.OK)).Total();
}
