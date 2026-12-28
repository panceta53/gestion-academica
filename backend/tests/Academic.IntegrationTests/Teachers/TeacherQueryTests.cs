using System.Net;
using System.Text.Json;
using Academic.IntegrationTests.Auth;
using Shouldly;

namespace Academic.IntegrationTests.Teachers;

// Read-only: every test sees the 2 seeded teachers.
[Trait("HU", "BE-PRO-01")]
public sealed class TeacherQueryTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    [Theory]
    [InlineData("", new[] { "Ana Torres", "Luis Mora" })]
    [InlineData("?direccion=desc", new[] { "Luis Mora", "Ana Torres" })]
    [InlineData("?ordenarPor=id&direccion=desc", new[] { "Luis Mora", "Ana Torres" })]
    [InlineData("?busqueda=%20MORA%20", new[] { "Luis Mora" })]
    [InlineData("?sinUsuario=true", new string[0])]
    [InlineData("?sinUsuario=false", new[] { "Ana Torres", "Luis Mora" })]
    public async Task The_list_is_searched_ordered_and_filtered(string query, string[] expected)
    {
        var page = await GetAsync(TeacherApi.Url + query);

        page.Names().ShouldBe(expected);
        page.GetProperty("totalRegistros").GetInt32().ShouldBe(expected.Length);
        page.GetProperty("tamanioPagina").GetInt32().ShouldBe(10);
    }

    [Theory]
    [InlineData("tamanioPagina=1000", "tamanioPagina", "El tamaño de página debe ser 10, 25 o 50.")]
    [InlineData("ordenarPor=clave", "ordenarPor", "Solo se puede ordenar por nombre o id.")]
    public async Task An_invalid_parameter_answers_400_under_its_name(string query, string field, string message)
    {
        var response = await SendAsync($"{TeacherApi.Url}?{query}", AuthApi.Admin);

        await response.ShouldBeFieldErrorAsync(field, message);
    }

    [Fact]
    public async Task A_filter_that_is_not_a_boolean_answers_400()
    {
        var response = await SendAsync($"{TeacherApi.Url}?sinUsuario=quizas", AuthApi.Admin);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(AuthApi.Admin)]
    [InlineData(AuthApi.Teacher)]
    public async Task Any_session_reads_the_list_and_one_teacher(string email)
    {
        var teacher = await GetAsync($"{TeacherApi.Url}/2", email);

        (await GetAsync(TeacherApi.Url, email)).Names().Count.ShouldBe(2);
        teacher.GetProperty("id").GetInt32().ShouldBe(2);
        teacher.GetProperty("nombre").GetString().ShouldBe("Luis Mora");
    }

    [Theory]
    [InlineData("999999")]
    [InlineData("0")]
    public async Task A_teacher_that_does_not_exist_answers_404(string id)
    {
        var response = await SendAsync($"{TeacherApi.Url}/{id}", AuthApi.Admin);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "El registro ya no existe.");
    }

    [Fact]
    public async Task The_list_needs_a_session()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        (await client.GetAsync(TeacherApi.Url)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private async Task<JsonElement> GetAsync(string url, string email = AuthApi.Admin) =>
        await (await SendAsync(url, email)).ReadJsonAsync(HttpStatusCode.OK);

    private async Task<HttpResponseMessage> SendAsync(string url, string email)
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(email);

        return await client.SendJsonAsync(HttpMethod.Get, url, token);
    }
}
