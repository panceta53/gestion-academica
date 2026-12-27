using System.Net;
using System.Text.Json;
using Academic.Api.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.IntegrationTests.Api;

[Trait("HU", "BE-BASE-01")]
public class HealthAndErrorTests
{
    // None of these tests reaches the database; the API only requires the setting to start.
    private static WebApplicationFactory<Program> CreateApi() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Academic", "Host=unused"));

    [Fact]
    public async Task Health_endpoint_answers_ok()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Unknown_route_answers_problem_details()
    {
        await using var factory = CreateApi();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/does-not-exist");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        JsonDocument.Parse(await response.Content.ReadAsStringAsync())
            .RootElement.GetProperty("status").GetInt32().ShouldBe(404);
    }

    // Scenario 2
    [Fact]
    public async Task Failing_endpoint_answers_problem_details_without_internal_data()
    {
        await using var factory = CreateApi().WithWebHostBuilder(host => host
            .ConfigureTestServices(services => services
                .AddControllers()
                .AddApplicationPart(typeof(ThrowingController).Assembly)));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/test/failure");

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("secret");
        JsonDocument.Parse(body).RootElement.GetProperty("title").GetString()
            .ShouldBe("Ocurrió un error inesperado.");
    }

    // Scenario 2
    [Fact]
    public async Task Unhandled_errors_do_not_leak_details()
    {
        var context = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        var exception = new InvalidOperationException("Host=db;Password=secret");

        var handled = await new GlobalExceptionHandler().TryHandleAsync(context, exception, CancellationToken.None);

        handled.ShouldBeTrue();
        context.Response.StatusCode.ShouldBe(500);
        context.Response.ContentType.ShouldNotBeNull().ShouldStartWith("application/problem+json");
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        body.ShouldNotContain("secret");
        JsonDocument.Parse(body).RootElement.GetProperty("title").GetString()
            .ShouldBe("Ocurrió un error inesperado.");
    }
}
