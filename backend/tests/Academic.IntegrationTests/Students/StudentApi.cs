using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Academic.IntegrationTests.Auth;
using Shouldly;

namespace Academic.IntegrationTests.Students;

internal static class StudentApi
{
    public const string Url = "/api/estudiantes";

    public static async Task<HttpResponseMessage> SendJsonAsync(
        this HttpClient client, HttpMethod method, string url, string token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Cookie", $"sesion={token}");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.ShouldBe(status);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
    }

    public static async Task ShouldBeProblemAsync(
        this HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        (await response.ReadJsonAsync(status)).GetProperty("detail").GetString().ShouldBe(detail);
    }

    public static async Task ShouldBeFieldErrorAsync(this HttpResponseMessage response, string field, string message)
    {
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        var errors = (await response.ReadJsonAsync(HttpStatusCode.BadRequest)).GetProperty("errors");
        errors.EnumerateObject().Select(property => property.Name).ShouldBe([field]);
        errors.GetProperty(field).EnumerateArray().Select(error => error.GetString()).ShouldBe([message]);
    }

    public static IReadOnlyList<string> Names(this JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("nombre").GetString()!)];

    public static IReadOnlyList<int> Ids(this JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt32())];
}
