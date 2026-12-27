using System.Net;
using Academic.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Academic.IntegrationTests.Students;

[Trait("HU", "BE-EST-01")]
public sealed class StudentWriteTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
{
    private const string NameMessage = "El nombre debe tener entre 3 y 100 caracteres.";
    private const string Missing = "El registro ya no existe.";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _admin = null!;

    public async Task InitializeAsync()
    {
        _factory = AuthApi.Create(database.ConnectionString);
        _client = _factory.CreateBrowser();
        _admin = await _client.SignInAsync(AuthApi.Admin);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    // Scenario 1 @RN-01
    [Fact]
    public async Task Creating_answers_201_with_the_trimmed_name_and_its_location()
    {
        var response = await CreateAsync("  Elena Ñáñez  ");

        var created = await response.ReadJsonAsync(HttpStatusCode.Created);
        created.GetProperty("nombre").GetString().ShouldBe("Elena Ñáñez");
        var location = response.Headers.Location.ShouldNotBeNull();
        location.AbsolutePath.ShouldBe($"{StudentApi.Url}/{created.GetProperty("id").GetInt32()}");
        var stored = await (await SendAsync(HttpMethod.Get, location.AbsolutePath)).ReadJsonAsync(HttpStatusCode.OK);
        stored.GetProperty("nombre").GetString().ShouldBe("Elena Ñáñez");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("     ")]
    [InlineData("  Ma  ")]
    public async Task A_short_name_is_rejected_and_nothing_changes(string? name)
    {
        var before = await CountAsync();

        var created = await CreateAsync(name);
        var updated = await SendAsync(HttpMethod.Put, $"{StudentApi.Url}/1", new { nombre = name });

        await created.ShouldBeFieldErrorAsync("nombre", NameMessage);
        await updated.ShouldBeFieldErrorAsync("nombre", NameMessage);
        (await CountAsync()).ShouldBe(before);
        (await NameOfAsync(1)).ShouldBe("Carlos Ruiz");
    }

    [Fact]
    public async Task The_limits_of_the_name_are_3_and_100_characters()
    {
        (await CreateAsync(" Eva ")).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await CreateAsync(new string('ñ', 100))).StatusCode.ShouldBe(HttpStatusCode.Created);
        await (await CreateAsync(new string('a', 101))).ShouldBeFieldErrorAsync("nombre", NameMessage);
    }

    [Fact]
    public async Task A_name_with_control_characters_is_rejected()
    {
        var response = await CreateAsync("Ana\0Ruiz");

        await response.ShouldBeFieldErrorAsync("nombre", "El nombre no es válido.");
    }

    [Fact]
    public async Task Updating_answers_200_with_the_trimmed_name()
    {
        var id = await NewStudentAsync("Ana Tores");

        var response = await SendAsync(HttpMethod.Put, $"{StudentApi.Url}/{id}", new { nombre = " Ana Torres " });

        (await response.ReadJsonAsync(HttpStatusCode.OK)).GetProperty("nombre").GetString().ShouldBe("Ana Torres");
        (await NameOfAsync(id)).ShouldBe("Ana Torres");
    }

    [Fact]
    public async Task Deleting_a_student_without_grades_answers_204_and_then_404()
    {
        var id = await NewStudentAsync("Sin Notas");

        var deleted = await SendAsync(HttpMethod.Delete, $"{StudentApi.Url}/{id}");
        var again = await SendAsync(HttpMethod.Delete, $"{StudentApi.Url}/{id}");

        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await again.ShouldBeProblemAsync(HttpStatusCode.NotFound, Missing);
        await (await SendAsync(HttpMethod.Get, $"{StudentApi.Url}/{id}"))
            .ShouldBeProblemAsync(HttpStatusCode.NotFound, Missing);
    }

    // Scenario 2 @RN-05
    [Fact]
    public async Task Deleting_a_student_with_grades_answers_409_and_keeps_it()
    {
        var response = await SendAsync(HttpMethod.Delete, $"{StudentApi.Url}/1");

        await response.ShouldBeProblemAsync(
            HttpStatusCode.Conflict, "No se puede eliminar: el estudiante tiene 4 notas registradas.");
        (await NameOfAsync(1)).ShouldBe("Carlos Ruiz");
    }

    [Fact]
    public async Task Updating_a_student_that_does_not_exist_answers_404()
    {
        var response = await SendAsync(HttpMethod.Put, $"{StudentApi.Url}/999999", new { nombre = "Nadie Aquí" });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, Missing);
    }

    // Scenario 3 @RN-08
    [Theory]
    [InlineData("POST", "")]
    [InlineData("PUT", "/2")]
    [InlineData("DELETE", "/2")]
    public async Task A_teacher_cannot_write(string method, string path)
    {
        var teacher = await _client.SignInAsync(AuthApi.Teacher);
        var before = await CountAsync();

        var response = await _client.SendJsonAsync(
            new HttpMethod(method), StudentApi.Url + path, teacher, new { nombre = "Intruso Nuevo" });

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, "No tiene permisos para realizar esta acción.");
        (await CountAsync()).ShouldBe(before);
        (await NameOfAsync(2)).ShouldBe("María Peña");
    }

    [Theory]
    [InlineData("%", "Cien % Real")]
    [InlineData("_", "Guion_Bajo")]
    [InlineData("\\", "Barra \\ Invertida")]
    public async Task A_wildcard_in_the_search_is_looked_for_as_text(string search, string name)
    {
        await NewStudentAsync(name);

        var response = await SendAsync(HttpMethod.Get, $"{StudentApi.Url}?busqueda={Uri.EscapeDataString(search)}");

        (await response.ReadJsonAsync(HttpStatusCode.OK)).Names().ShouldBe([name]);
    }

    // Equal names keep a stable order between pages.
    [Theory]
    [InlineData("asc")]
    [InlineData("desc")]
    public async Task Students_with_the_same_name_are_ordered_by_id(string direction)
    {
        var first = await NewStudentAsync($"Gemelo {direction}");
        var second = await NewStudentAsync($"Gemelo {direction}");

        var response = await SendAsync(
            HttpMethod.Get, $"{StudentApi.Url}?busqueda=Gemelo%20{direction}&direccion={direction}");

        (await response.ReadJsonAsync(HttpStatusCode.OK)).Ids().ShouldBe([first, second]);
    }

    [Theory]
    [InlineData("POST", "")]
    [InlineData("PUT", "/2")]
    public async Task A_body_over_4_KB_is_rejected_as_too_large(string method, string path)
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        factory.UseKestrel(0);
        factory.StartServer();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        // The session cookie is Secure, so it is sent by hand over the plain address of the test server.
        var login = await client.LoginAsync(AuthApi.Admin, AuthApi.Password);

        var response = await client.SendJsonAsync(
            new HttpMethod(method), StudentApi.Url + path, AuthApi.SessionToken(login),
            new { nombre = new string('a', 5000) });

        var problem = await response.ReadJsonAsync(HttpStatusCode.RequestEntityTooLarge);
        problem.GetProperty("title").GetString().ShouldBe("La solicitud es demasiado grande.");
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null) =>
        _client.SendJsonAsync(method, url, _admin, body);

    private Task<HttpResponseMessage> CreateAsync(string? name) =>
        SendAsync(HttpMethod.Post, StudentApi.Url, new { nombre = name });

    private async Task<int> NewStudentAsync(string name) =>
        (await (await CreateAsync(name)).ReadJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetInt32();

    private async Task<int> CountAsync() =>
        (await (await SendAsync(HttpMethod.Get, StudentApi.Url)).ReadJsonAsync(HttpStatusCode.OK))
        .GetProperty("totalRegistros").GetInt32();

    private async Task<string?> NameOfAsync(int id) =>
        (await (await SendAsync(HttpMethod.Get, $"{StudentApi.Url}/{id}")).ReadJsonAsync(HttpStatusCode.OK))
        .GetProperty("nombre").GetString();
}
