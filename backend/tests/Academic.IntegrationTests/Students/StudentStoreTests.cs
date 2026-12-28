using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Students;
using Academic.Domain.Students;
using Academic.IntegrationTests.Auth;
using Academic.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.IntegrationTests.Students;

[Trait("HU", "BE-EST-01")]
public sealed class StudentStoreTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    // Byte order would put "Álvaro" after "Zoe" and "María" after "Mariana". Every name carries the same
    // mark, so the search leaves the seeded students out.
    [Theory]
    [InlineData("asc", new[] { "Álvaro Qx", "María Qx", "María Qx", "Mariana Qx", "Zoe Qx" })]
    [InlineData("desc", new[] { "Zoe Qx", "Mariana Qx", "María Qx", "María Qx", "Álvaro Qx" })]
    public async Task Names_are_ordered_as_Spanish_readers_expect(string direction, string[] expected)
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();
        var students = scope.ServiceProvider.GetRequiredService<IStudentStore>();
        var query = new ListStudentsQuery(
            new PageRequest(1, 10), "Qx", ListStudentsQuery.SortByName, direction);
        foreach (var name in new[] { "Zoe Qx", "Mariana Qx", "María Qx", "Álvaro Qx", "María Qx" })
        {
            if ((await students.ListAsync(query, CancellationToken.None)).Items.Count(x => x.Name == name)
                < expected.Count(x => x == name))
            {
                await students.AddAsync(new Student(name), CancellationToken.None);
            }
        }

        var page = await students.ListAsync(query, CancellationToken.None);

        page.Items.Select(student => student.Name).ToList().ShouldBe(expected);
        // Equal names keep the order of their ids in both directions.
        var twins = page.Items.Where(student => student.Name == "María Qx").Select(student => student.Id).ToList();
        twins.ShouldBe(twins.Order());
    }

    // The foreign key is what holds when a grade appears after the grades were counted.
    [Fact]
    public async Task Deleting_a_student_with_grades_is_stopped_by_the_database()
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();
        var students = scope.ServiceProvider.GetRequiredService<IStudentStore>();

        var outcome = await students.DeleteAsync(1, CancellationToken.None);

        outcome.ShouldBe(DeleteOutcome.InUse);
        (await students.FindAsync(1, CancellationToken.None)).ShouldNotBeNull();
    }

    private ServiceProvider Services() => new ServiceCollection()
        .AddLogging()
        .AddInfrastructure(new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:Academic", database.ConnectionString)])
            .Build())
        .BuildServiceProvider();
}
