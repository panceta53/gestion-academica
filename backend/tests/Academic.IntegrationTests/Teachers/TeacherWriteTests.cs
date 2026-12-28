using System.Net;
using Academic.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Academic.IntegrationTests.Teachers;

[Trait("HU", "BE-PRO-01")]
public sealed class TeacherWriteTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncLifetime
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

    [Fact]
    public async Task Creating_answers_201_with_the_trimmed_name_and_its_location()
    {
        var response = await CreateAsync("  Elena Ñáñez  ");

        var created = await response.ReadJsonAsync(HttpStatusCode.Created);
        created.GetProperty("nombre").GetString().ShouldBe("Elena Ñáñez");
        var location = response.Headers.Location.ShouldNotBeNull();
        location.AbsolutePath.ShouldBe($"{TeacherApi.Url}/{created.GetProperty("id").GetInt32()}");
        (await NameOfAsync(created.GetProperty("id").GetInt32())).ShouldBe("Elena Ñáñez");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  Ma  ")]
    public async Task A_short_name_is_rejected_and_nothing_changes(string? name)
    {
        var before = await CountAsync();

        var created = await CreateAsync(name);
        var updated = await SendAsync(HttpMethod.Put, $"{TeacherApi.Url}/1", new { nombre = name });

        await created.ShouldBeFieldErrorAsync("nombre", NameMessage);
        await updated.ShouldBeFieldErrorAsync("nombre", NameMessage);
        (await CountAsync()).ShouldBe(before);
        (await NameOfAsync(1)).ShouldBe("Ana Torres");
    }

    [Fact]
    public async Task Updating_answers_200_with_the_trimmed_name()
    {
        var id = await NewTeacherAsync("Ana Tores");

        var response = await SendAsync(HttpMethod.Put, $"{TeacherApi.Url}/{id}", new { nombre = " Ana Torres Gil " });

        (await response.ReadJsonAsync(HttpStatusCode.OK)).GetProperty("nombre").GetString().ShouldBe("Ana Torres Gil");
        (await NameOfAsync(id)).ShouldBe("Ana Torres Gil");
    }

    [Fact]
    public async Task Updating_a_teacher_that_does_not_exist_answers_404()
    {
        var response = await SendAsync(HttpMethod.Put, $"{TeacherApi.Url}/999999", new { nombre = "Nadie Aquí" });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, Missing);
    }

    [Fact]
    public async Task Deleting_a_free_teacher_answers_204_and_then_404()
    {
        var id = await NewTeacherAsync("Sin Notas");

        var deleted = await SendAsync(HttpMethod.Delete, $"{TeacherApi.Url}/{id}");
        var again = await SendAsync(HttpMethod.Delete, $"{TeacherApi.Url}/{id}");

        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await again.ShouldBeProblemAsync(HttpStatusCode.NotFound, Missing);
    }

    // Scenario 1 @RN-18
    [Fact]
    public async Task Deleting_a_teacher_with_an_account_answers_409_and_keeps_it()
    {
        var id = await NewTeacherAsync("Con Cuenta");
        await database.LinkUserAsync(id);

        var response = await SendAsync(HttpMethod.Delete, $"{TeacherApi.Url}/{id}");

        await response.ShouldBeProblemAsync(
            HttpStatusCode.Conflict, "No se puede eliminar: el profesor está vinculado a un usuario.");
        (await NameOfAsync(id)).ShouldBe("Con Cuenta");
    }

    // Scenario 2 @RN-05: the grades are reported before the account.
    [Fact]
    public async Task Deleting_a_teacher_with_grades_and_an_account_answers_409_about_the_grades()
    {
        var id = await NewTeacherAsync("Luis Siete");
        await database.LinkUserAsync(id);
        await database.AddGradesAsync(id, 7);

        var response = await SendAsync(HttpMethod.Delete, $"{TeacherApi.Url}/{id}");

        await response.ShouldBeProblemAsync(
            HttpStatusCode.Conflict, "No se puede eliminar: el profesor tiene 7 notas registradas.");
        (await NameOfAsync(id)).ShouldBe("Luis Siete");
    }

    // @RN-08
    [Theory]
    [InlineData("POST", "")]
    [InlineData("PUT", "/2")]
    [InlineData("DELETE", "/2")]
    public async Task A_teacher_cannot_write(string method, string path)
    {
        var teacher = await _client.SignInAsync(AuthApi.Teacher);
        var before = await CountAsync();

        var response = await _client.SendJsonAsync(
            new HttpMethod(method), TeacherApi.Url + path, teacher, new { nombre = "Intruso Nuevo" });

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, "No tiene permisos para realizar esta acción.");
        (await CountAsync()).ShouldBe(before);
        (await NameOfAsync(2)).ShouldBe("Luis Mora");
    }

    [Fact]
    public async Task The_filter_without_account_combines_with_the_search_and_the_pages()
    {
        var ids = new List<int>();
        for (var number = 10; number < 22; number++)
        {
            ids.Add(await NewTeacherAsync($"Combinado {number}"));
        }

        await database.LinkUserAsync(ids[0]);

        var response = await SendAsync(
            HttpMethod.Get, $"{TeacherApi.Url}?sinUsuario=true&busqueda=combinado&pagina=2");

        var page = await response.ReadJsonAsync(HttpStatusCode.OK);
        page.GetProperty("totalRegistros").GetInt32().ShouldBe(11);
        page.Names().ShouldBe(["Combinado 21"]);
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null) =>
        _client.SendJsonAsync(method, url, _admin, body);

    private Task<HttpResponseMessage> CreateAsync(string? name) =>
        SendAsync(HttpMethod.Post, TeacherApi.Url, new { nombre = name });

    private async Task<int> NewTeacherAsync(string name) =>
        (await (await CreateAsync(name)).ReadJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetInt32();

    private async Task<int> CountAsync() =>
        (await (await SendAsync(HttpMethod.Get, TeacherApi.Url)).ReadJsonAsync(HttpStatusCode.OK))
        .GetProperty("totalRegistros").GetInt32();

    private async Task<string?> NameOfAsync(int id) =>
        (await (await SendAsync(HttpMethod.Get, $"{TeacherApi.Url}/{id}")).ReadJsonAsync(HttpStatusCode.OK))
        .GetProperty("nombre").GetString();
}
