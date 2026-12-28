using System.Globalization;
using System.Net;
using System.Text.Json;
using Academic.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Academic.IntegrationTests.Grades;

[Trait("HU", "BE-NOT-01")]
public sealed class GradeQueryTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
{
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

    [Fact]
    public async Task The_administrator_sees_every_grade_newest_first_with_both_names()
    {
        var page = await ListAsync(_admin);

        page.Total().ShouldBe(120);
        page.Ids().ShouldBe(page.Ids().OrderByDescending(id => id));
        var first = page.Items()[0];
        first.EnumerateObject().Select(property => property.Name).ShouldBe(
            ["id", "nombre", "idProfesor", "nombreProfesor", "idEstudiante", "nombreEstudiante", "valor"],
            ignoreOrder: true);
        first.GetProperty("nombreEstudiante").GetString().ShouldNotBeNullOrEmpty();
        first.GetProperty("nombreProfesor").GetString().ShouldBeOneOf("Ana Torres", "Luis Mora");
    }

    // Scenario 1 @RN-07
    [Theory]
    [InlineData("")]
    [InlineData("?idProfesor=1")]
    public async Task A_teacher_sees_only_their_own_grades(string query)
    {
        var page = await ListAsync(_ana, query + (query.Length == 0 ? "?" : "&") + "tamanioPagina=50");

        page.Total().ShouldBe(60);
        page.Items().ShouldAllBe(grade => grade.GetProperty("idProfesor").GetInt32() == GradeApi.Ana);
    }

    [Theory]
    [InlineData("?idProfesor=2")]
    [InlineData("?idProfesor=999")]
    public async Task A_teacher_asking_for_another_teacher_is_forbidden_and_gets_no_data(string query)
    {
        var response = await _client.SendJsonAsync(HttpMethod.Get, GradeApi.Url + query, _ana);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, GradeApi.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldNotContain("items");
    }

    // Scenario 2 @RN-07
    [Fact]
    public async Task A_teacher_cannot_read_a_grade_of_another_teacher()
    {
        var foreign = (await ListAsync(_admin, "?idProfesor=2")).Ids()[0];
        var own = (await ListAsync(_ana)).Ids()[0];

        var forbidden = await _client.SendJsonAsync(HttpMethod.Get, $"{GradeApi.Url}/{foreign}", _ana);
        var allowed = await _client.SendJsonAsync(HttpMethod.Get, $"{GradeApi.Url}/{own}", _ana);

        await forbidden.ShouldBeProblemAsync(HttpStatusCode.Forbidden, GradeApi.Forbidden);
        (await allowed.ReadJsonAsync(HttpStatusCode.OK)).GetProperty("id").GetInt32().ShouldBe(own);
    }

    [Fact]
    public async Task A_grade_that_does_not_exist_answers_404()
    {
        var response = await _client.SendJsonAsync(HttpMethod.Get, $"{GradeApi.Url}/999999", _ana);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, GradeApi.Missing);
    }

    [Fact]
    public async Task Without_a_session_the_grades_answer_401()
    {
        var list = await _client.GetAsync(GradeApi.Url);
        var one = await _client.GetAsync($"{GradeApi.Url}/1");

        list.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        one.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // Scenario 3 @RN-11
    [Fact]
    public async Task The_search_and_both_filters_apply_together()
    {
        var page = await ListAsync(_admin, "?idEstudiante=1&idProfesor=1&busqueda=parcial%202");

        page.Total().ShouldBe(1);
        var grade = page.Items()[0];
        grade.GetProperty("nombre").GetString().ShouldBe("Parcial 2");
        grade.GetProperty("nombreEstudiante").GetString().ShouldBe("Carlos Ruiz");
    }

    [Fact]
    public async Task Filtering_by_a_student_that_does_not_exist_gives_an_empty_list()
    {
        (await ListAsync(_admin, "?idEstudiante=999999")).Total().ShouldBe(0);
    }

    [Theory]
    [InlineData("nombre", "nombre")]
    [InlineData("estudiante", "nombreEstudiante")]
    [InlineData("profesor", "nombreProfesor")]
    public async Task It_orders_by_each_text_column_in_spanish_order_with_the_id_as_tiebreaker(
        string field, string property)
    {
        var page = await ListAsync(_admin, $"?ordenarPor={field}&tamanioPagina=50");

        var comparer = StringComparer.Create(new CultureInfo("es-CO"), ignoreCase: false);
        var rows = page.Items()
            .Select(item => (Text: item.GetProperty(property).GetString()!, Id: item.GetProperty("id").GetInt32()))
            .ToList();
        rows.ShouldBe(rows.OrderBy(row => row.Text, comparer).ThenBy(row => row.Id));
    }

    [Fact]
    public async Task It_orders_by_value_and_by_id_in_both_directions()
    {
        var byValue = (await ListAsync(_admin, "?ordenarPor=valor&direccion=desc&tamanioPagina=50")).Items()
            .Select(item => (Value: item.GetProperty("valor").GetDecimal(), Id: item.GetProperty("id").GetInt32()))
            .ToList();
        var byId = (await ListAsync(_admin, "?ordenarPor=id")).Ids();

        byValue.ShouldBe(byValue.OrderByDescending(row => row.Value).ThenBy(row => row.Id));
        byId.ShouldBe(byId.Order());
    }

    [Theory]
    [InlineData("?ordenarPor=contrasena", "ordenarPor")]
    [InlineData("?tamanioPagina=11", "tamanioPagina")]
    [InlineData("?idEstudiante=abc", "idEstudiante")]
    public async Task An_invalid_parameter_answers_400_on_its_field(string query, string field)
    {
        var response = await _client.SendJsonAsync(HttpMethod.Get, GradeApi.Url + query, _admin);

        var errors = (await response.ReadJsonAsync(HttpStatusCode.BadRequest)).GetProperty("errors");
        errors.EnumerateObject().Select(property => property.Name).ShouldBe([field]);
    }

    [Fact]
    public async Task The_message_names_every_column_it_can_order_by()
    {
        var response = await _client.SendJsonAsync(HttpMethod.Get, $"{GradeApi.Url}?ordenarPor=x", _admin);

        await response.ShouldBeFieldErrorAsync(
            "ordenarPor", "Solo se puede ordenar por estudiante, profesor, valor, nombre o id.");
    }

    [Theory]
    [InlineData("valorMin=3")]
    [InlineData("valorMax=2.99")]
    [InlineData("valorMin=2.5&valorMax=3.5")]
    [InlineData("valorMin=0&valorMax=5.00")]
    public async Task It_filters_by_a_range_of_values(string range)
    {
        var (minimum, maximum) = Bounds(range);
        var expected = (await AllAsync(_admin)).Count(grade => Value(grade) >= minimum && Value(grade) <= maximum);

        var filtered = await AllAsync(_admin, "&" + range);

        expected.ShouldBeGreaterThan(0);
        filtered.Count.ShouldBe(expected);
        filtered.ShouldAllBe(grade => Value(grade) >= minimum && Value(grade) <= maximum);
    }

    [Fact]
    public async Task Both_ends_of_the_range_are_included()
    {
        var value = Value((await AllAsync(_admin))[0]).ToString(CultureInfo.InvariantCulture);

        var page = await ListAsync(_admin, $"?valorMin={value}&valorMax={value}");

        page.Total().ShouldBeGreaterThan(0);
        page.Items().ShouldAllBe(grade => Value(grade).ToString(CultureInfo.InvariantCulture) == value);
    }

    // @RN-07
    [Fact]
    public async Task A_teacher_filtering_by_value_still_sees_only_their_own_grades()
    {
        var expected = (await AllAsync(_admin, "&idProfesor=1")).Count(grade => Value(grade) <= 2.99m);

        var filtered = await AllAsync(_ana, "&valorMax=2.99");

        expected.ShouldBeGreaterThan(0);
        filtered.Count.ShouldBe(expected);
        filtered.ShouldAllBe(grade => grade.GetProperty("idProfesor").GetInt32() == GradeApi.Ana);
    }

    [Fact]
    public async Task An_empty_bound_is_no_bound()
    {
        (await ListAsync(_admin, "?valorMin=&valorMax=")).Total().ShouldBe(120);
    }

    [Theory]
    [InlineData("valorMin", "5.01")]
    [InlineData("valorMin", "-1")]
    [InlineData("valorMax", "3.999")]
    [InlineData("valorMax", "abc")]
    // A comma is not a decimal separator here, and reading it as a thousands one would change the number.
    [InlineData("valorMin", "3,5")]
    [InlineData("valorMax", "0,05")]
    public async Task A_bound_that_is_not_a_grade_value_answers_400_on_its_parameter(string name, string value)
    {
        var response = await _client.SendJsonAsync(HttpMethod.Get, $"{GradeApi.Url}?{name}={value}", _admin);

        await response.ShouldBeFieldErrorAsync(name, "El valor debe estar entre 0.00 y 5.00.");
    }

    [Fact]
    public async Task A_minimum_above_the_maximum_answers_400()
    {
        var response = await _client.SendJsonAsync(HttpMethod.Get, $"{GradeApi.Url}?valorMin=4&valorMax=3", _admin);

        await response.ShouldBeFieldErrorAsync("valorMin", "El valor mínimo no puede ser mayor que el máximo.");
    }

    private static decimal Value(JsonElement grade) => grade.GetProperty("valor").GetDecimal();

    private static (decimal Minimum, decimal Maximum) Bounds(string range)
    {
        var bounds = range.Split('&').Select(part => part.Split('=')).ToDictionary(
            part => part[0], part => decimal.Parse(part[1], CultureInfo.InvariantCulture));

        return (bounds.GetValueOrDefault("valorMin", 0m), bounds.GetValueOrDefault("valorMax", 5m));
    }

    // Every page of a list, so that a filtered one can be compared with the whole.
    private async Task<List<JsonElement>> AllAsync(string token, string filters = "")
    {
        var rows = new List<JsonElement>();
        JsonElement page;
        var number = 1;
        do
        {
            page = await ListAsync(token, $"?tamanioPagina=50&pagina={number++}{filters}");
            rows.AddRange(page.Items());
        }
        while (rows.Count < page.Total());

        return rows;
    }

    private async Task<JsonElement> ListAsync(string token, string query = "") =>
        await (await _client.SendJsonAsync(HttpMethod.Get, GradeApi.Url + query, token))
            .ReadJsonAsync(HttpStatusCode.OK);
}
