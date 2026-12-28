using Academic.Application.Grades;
using Academic.Domain.Grades;
using Academic.Infrastructure;
using Academic.IntegrationTests.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.IntegrationTests.Grades;

[Trait("HU", "BE-NOT-02")]
public sealed class GradeStoreTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    // The write itself is limited to the owner, so a grade reassigned after the checks stays untouched.
    [Fact]
    public async Task A_write_limited_to_an_owner_does_not_touch_the_grade_of_another_teacher()
    {
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddInfrastructure(new ConfigurationBuilder()
                .AddInMemoryCollection([new("ConnectionStrings:Academic", database.ConnectionString)])
                .Build())
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var grades = scope.ServiceProvider.GetRequiredService<IGradeStore>();
        var (_, id) = await grades.AddAsync(
            new Grade("De Luis", GradeApi.Luis, 1, 4m), CancellationToken.None);

        var updated = await grades.UpdateAsync(
            id, new Grade("Alterada", GradeApi.Ana, 1, 1m), GradeApi.Ana, CancellationToken.None);
        var deleted = await grades.DeleteAsync(id, GradeApi.Ana, CancellationToken.None);

        updated.ShouldBe(GradeWrite.NotFound);
        deleted.ShouldBeFalse();
        var stored = (await grades.FindAsync(id, CancellationToken.None)).ShouldNotBeNull();
        (stored.Name, stored.TeacherId, stored.Value).ShouldBe(("De Luis", GradeApi.Luis, 4m));
    }

    // What disappears after the checks is stopped by the foreign keys, and told apart.
    [Theory]
    [InlineData(999999, 1, GradeWrite.TeacherMissing)]
    [InlineData(GradeApi.Ana, 999999, GradeWrite.StudentMissing)]
    public async Task A_missing_reference_is_reported_by_the_database(int teacher, int student, GradeWrite expected)
    {
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddInfrastructure(new ConfigurationBuilder()
                .AddInMemoryCollection([new("ConnectionStrings:Academic", database.ConnectionString)])
                .Build())
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var grades = scope.ServiceProvider.GetRequiredService<IGradeStore>();

        var added = await grades.AddAsync(
            new Grade("Huérfana", teacher, student, 1m), CancellationToken.None);
        var updated = await grades.UpdateAsync(
            1, new Grade("Huérfana", teacher, student, 1m), null, CancellationToken.None);

        added.Outcome.ShouldBe(expected);
        updated.ShouldBe(expected);
    }
}
