using Academic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.IntegrationTests.Api;

[Trait("HU", "BE-BASE-01")]
public class RequestRetryTests
{
    // A command timeout counts as transient, so a retry policy here would run a slow query again and again.
    [Fact]
    public async Task A_request_runs_a_timed_out_operation_only_once()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Academic", "Host=unused"));
        await using var scope = factory.Services.CreateAsyncScope();
        var strategy = scope.ServiceProvider.GetRequiredService<AcademicDbContext>().Database.CreateExecutionStrategy();
        var attempts = 0;

        await Should.ThrowAsync<Exception>(() => strategy.ExecuteAsync(() =>
        {
            attempts++;
            throw new TimeoutException();
        }));

        attempts.ShouldBe(1);
    }
}
