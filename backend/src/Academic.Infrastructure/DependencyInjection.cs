using Academic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Academic.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "Academic";

    // Requests do not retry: a command timeout counts as transient, so a slow query would run again and again.
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration) =>
        services.AddDbContext<AcademicDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

    /// <summary>
    /// Applies the pending migrations, waiting out a database that is still starting (about 20 s).
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        var options = new DbContextOptionsBuilder<AcademicDbContext>()
            .UseLoggerFactory(services.GetRequiredService<ILoggerFactory>())
            .UseNpgsql(
                services.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName),
                npgsql => npgsql.EnableRetryOnFailure(
                    maxRetryCount: 6, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null))
            .Options;
        await using var context = new AcademicDbContext(options);

        // Npgsql reads the migration history outside the retry strategy, so the whole call goes inside it.
        await context.Database.CreateExecutionStrategy().ExecuteAsync(() => context.Database.MigrateAsync());
    }
}
