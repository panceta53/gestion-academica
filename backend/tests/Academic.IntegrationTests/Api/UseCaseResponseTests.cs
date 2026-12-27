using System.Net;
using System.Text;
using System.Text.Json;
using Academic.Application;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.IntegrationTests.Api;

[Trait("HU", "BE-BASE-01")]
public sealed class UseCaseResponseTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Academic", "Host=unused")
            .ConfigureTestServices(services => services
                .AddUseCases(typeof(ProbeController).Assembly)
                .AddControllers()
                .AddApplicationPart(typeof(ProbeController).Assembly)));

    public void Dispose() => _factory.Dispose();

    // Scenario 1 @RN-11
    [Theory]
    [InlineData("tamanioPagina=1000", "tamanioPagina", "El tamaño de página debe ser 10, 25 o 50.")]
    [InlineData("pagina=0", "pagina", "La página debe ser mayor o igual a 1.")]
    [InlineData("pagina=-1", "pagina", "La página debe ser mayor o igual a 1.")]
    public async Task Invalid_paging_answers_400_with_the_error_of_the_field(string query, string field, string message)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/test/probe?{query}");

        var problem = await ReadProblemAsync(response, HttpStatusCode.BadRequest);
        problem.GetProperty("errors").GetProperty(field).EnumerateArray()
            .Select(error => error.GetString()).ShouldBe([message]);
    }

    [Fact]
    public async Task Valid_request_answers_the_value_of_the_use_case()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/test/probe?tamanioPagina=25");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("25");
    }

    [Theory]
    [InlineData("missing", HttpStatusCode.NotFound, "El registro no existe.")]
    [InlineData("conflict", HttpStatusCode.Conflict, "El registro tiene notas.")]
    public async Task Failed_use_case_answers_problem_details(string route, HttpStatusCode status, string detail)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/test/probe/{route}");

        (await ReadProblemAsync(response, status)).GetProperty("detail").GetString().ShouldBe(detail);
    }

    [Fact]
    public async Task Malformed_json_body_answers_400()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        using var body = new StringContent("{ \"name\": ", Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/test/probe", body);

        await ReadProblemAsync(response, HttpStatusCode.BadRequest);
    }

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
    }
}
