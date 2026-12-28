using Academic.Application.Common.People;
using Academic.Application.Teachers;
using Academic.Infrastructure;
using Academic.IntegrationTests.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.IntegrationTests.Teachers;

[Trait("HU", "BE-PRO-01")]
public sealed class TeacherStoreTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    // The foreign keys are what hold when an account or a grade appears after the checks.
    [Fact]
    public async Task Deleting_a_teacher_with_only_an_account_is_stopped_by_the_database()
    {
        await database.ExecuteAsync("""INSERT INTO "Profesor" (id, nombre) VALUES (100, 'Solo Cuenta')""");
        await database.LinkUserAsync(100);
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddInfrastructure(new ConfigurationBuilder()
                .AddInMemoryCollection([new("ConnectionStrings:Academic", database.ConnectionString)])
                .Build())
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var teachers = scope.ServiceProvider.GetRequiredService<ITeacherStore>();

        var outcome = await teachers.DeleteAsync(100, CancellationToken.None);

        outcome.ShouldBe(DeleteOutcome.InUse);
        (await teachers.FindAsync(100, CancellationToken.None)).ShouldNotBeNull();
    }
}
