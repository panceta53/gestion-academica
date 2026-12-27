using System.Net;
using Academic.IntegrationTests.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Academic.IntegrationTests.Students;

// Read-only: every test sees the 30 seeded students.
[Trait("HU", "BE-EST-01")]
public sealed class StudentQueryTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    [Fact]
    public async Task The_first_page_has_ten_students_ordered_by_name()
    {
        var page = await GetAsync(StudentApi.Url);

        page.EnumerateObject().Select(property => property.Name).ShouldBe(
            ["items", "paginaActual", "tamanioPagina", "totalRegistros", "totalPaginas"], ignoreOrder: true);
        page.GetProperty("paginaActual").GetInt32().ShouldBe(1);
        page.GetProperty("tamanioPagina").GetInt32().ShouldBe(10);
        page.GetProperty("totalRegistros").GetInt32().ShouldBe(30);
        page.GetProperty("totalPaginas").GetInt32().ShouldBe(3);
        page.Names().Count.ShouldBe(10);
        page.Names().Take(3).ShouldBe(["Ana María Zúñiga", "Andrés Muñoz", "Camilo Ortiz"]);
        page.GetProperty("items")[0].EnumerateObject().Select(property => property.Name).ShouldBe(["id", "nombre"]);
    }

    [Theory]
    [InlineData("ordenarPor=id", new[] { 1, 2, 3 })]
    [InlineData("ordenarPor=id&direccion=desc", new[] { 30, 29, 28 })]
    [InlineData("ordenarPor=nombre&direccion=asc", new[] { 30, 5, 9 })]
    [InlineData("direccion=desc", new[] { 8, 23, 6 })]
    public async Task The_list_is_ordered_by_the_requested_column(string query, int[] first)
    {
        var page = await GetAsync($"{StudentApi.Url}?{query}");

        page.Ids().Take(3).ShouldBe(first);
    }

    [Fact]
    public async Task The_pages_split_the_whole_list_without_repeating()
    {
        var first = await GetAsync($"{StudentApi.Url}?tamanioPagina=25");
        var second = await GetAsync($"{StudentApi.Url}?tamanioPagina=25&pagina=2");
        var past = await GetAsync($"{StudentApi.Url}?tamanioPagina=25&pagina=3");

        first.Ids().Concat(second.Ids()).Distinct().Count().ShouldBe(30);
        past.Ids().ShouldBeEmpty();
        past.GetProperty("totalRegistros").GetInt32().ShouldBe(30);
    }

    [Fact]
    public async Task The_search_ignores_case_and_surrounding_spaces()
    {
        var page = await GetAsync($"{StudentApi.Url}?busqueda=%20PE%C3%91A%20");

        page.Names().ShouldBe(["Luciana Peñaranda", "María Peña"]);
        page.GetProperty("totalRegistros").GetInt32().ShouldBe(2);
    }

    [Theory]
    [InlineData("tamanioPagina=1000", "tamanioPagina", "El tamaño de página debe ser 10, 25 o 50.")]
    [InlineData("pagina=0", "pagina", "La página debe ser mayor o igual a 1.")]
    [InlineData("ordenarPor=clave", "ordenarPor", "Solo se puede ordenar por nombre o id.")]
    [InlineData("direccion=up", "direccion", "La dirección debe ser asc o desc.")]
    [InlineData("busqueda=%00", "busqueda", "La búsqueda no es válida.")]
    public async Task An_invalid_parameter_answers_400_under_its_name(string query, string field, string message)
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(AuthApi.Admin);

        var response = await client.SendJsonAsync(HttpMethod.Get, $"{StudentApi.Url}?{query}", token);

        await response.ShouldBeFieldErrorAsync(field, message);
    }

    [Fact]
    public async Task A_search_longer_than_100_characters_answers_400()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(AuthApi.Admin);

        var response = await client.SendJsonAsync(
            HttpMethod.Get, $"{StudentApi.Url}?busqueda={new string('a', 101)}", token);

        await response.ShouldBeFieldErrorAsync("busqueda", "La búsqueda no puede superar 100 caracteres.");
    }

    [Theory]
    [InlineData(AuthApi.Admin)]
    [InlineData(AuthApi.Teacher)]
    public async Task Any_session_reads_one_student(string email)
    {
        var student = await GetAsync($"{StudentApi.Url}/2", email);

        student.GetProperty("id").GetInt32().ShouldBe(2);
        student.GetProperty("nombre").GetString().ShouldBe("María Peña");
    }

    [Theory]
    [InlineData("999999")]
    [InlineData("0")]
    public async Task A_student_that_does_not_exist_answers_404(string id)
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(AuthApi.Admin);

        var response = await client.SendJsonAsync(HttpMethod.Get, $"{StudentApi.Url}/{id}", token);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "El registro ya no existe.");
    }

    [Fact]
    public async Task An_id_that_is_not_a_number_answers_404()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(AuthApi.Admin);

        var response = await client.SendJsonAsync(HttpMethod.Get, $"{StudentApi.Url}/abc", token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_list_needs_a_session()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();

        (await client.GetAsync(StudentApi.Url)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private async Task<System.Text.Json.JsonElement> GetAsync(string url, string email = AuthApi.Admin)
    {
        await using WebApplicationFactory<Program> factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        var token = await client.SignInAsync(email);

        return await (await client.SendJsonAsync(HttpMethod.Get, url, token)).ReadJsonAsync(HttpStatusCode.OK);
    }
}
