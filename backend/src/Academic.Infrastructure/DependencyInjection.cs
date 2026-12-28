using System.Globalization;
using Academic.Application.Auth;
using Academic.Application.Dashboard;
using Academic.Application.Grades;
using Academic.Application.Students;
using Academic.Application.Teachers;
using Academic.Application.Users;
using Academic.Infrastructure.Persistence;
using Academic.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Academic.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "Academic";

    // Requests do not retry: a command timeout counts as transient, so a slow query would run again and again.
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AcademicDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

        services.AddOptions<JwtOptions>().Configure(options =>
        {
            options.SigningKey = configuration["Jwt:SigningKey"] ?? string.Empty;
            if (configuration["Jwt:SessionMinutes"] is { } value)
            {
                options.SessionLifetime = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
                    && minutes > 0
                        ? TimeSpan.FromMinutes(minutes)
                        : throw new InvalidOperationException(
                            "The session length must be a positive whole number of minutes. Fix the Jwt__SessionMinutes environment variable.");
            }
        });
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddSingleton<ILoginAttemptLimiter, LoginAttemptLimiter>();
        services.AddScoped<IUserAccounts, UserAccounts>();
        services.AddScoped<IStudentStore, StudentStore>();
        services.AddScoped<ITeacherStore, TeacherStore>();
        services.AddScoped<IGradeStore, GradeStore>();
        services.AddScoped<IUserStore, UserStore>();
        services.AddScoped<IDashboardStore, DashboardStore>();

        return services;
    }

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
