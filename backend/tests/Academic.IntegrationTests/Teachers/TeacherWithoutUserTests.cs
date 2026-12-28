using System.Net;
using Academic.IntegrationTests.Auth;
using Shouldly;

namespace Academic.IntegrationTests.Teachers;

[Trait("HU", "BE-PRO-01")]
public sealed class TeacherWithoutUserTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    // Scenario 3 @RN-01: three teachers, two with an account.
    [Fact]
    public async Task Only_the_teachers_without_an_account_are_listed()
    {
        await using var factory = AuthApi.Create(database.ConnectionString);
        using var client = factory.CreateBrowser();
        var admin = await client.SignInAsync(AuthApi.Admin);
        var created = await client.SendJsonAsync(HttpMethod.Post, TeacherApi.Url, admin, new { nombre = "Marta Gil" });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await client.SendJsonAsync(HttpMethod.Get, $"{TeacherApi.Url}?sinUsuario=true", admin);

        var page = await response.ReadJsonAsync(HttpStatusCode.OK);
        page.Names().ShouldBe(["Marta Gil"]);
        page.GetProperty("totalRegistros").GetInt32().ShouldBe(1);
    }
}
