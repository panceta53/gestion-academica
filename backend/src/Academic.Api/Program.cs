using Academic.Api.Auth;
using Academic.Api.Errors;
using Academic.Application;
using Academic.Infrastructure;
using Academic.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSessionAuthentication();
builder.Services.AddTrustedProxy();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();

var app = builder.Build();

// Checked after Build so that the EF tools, which stop there, can run without a database.
if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Academic")))
{
    throw new InvalidOperationException(
        "The 'Academic' connection string is not configured. Set the ConnectionStrings__Academic environment variable.");
}

if (!app.Services.GetRequiredService<IOptions<JwtOptions>>().Value.HasStrongKey)
{
    throw new InvalidOperationException(
        "The session signing key is missing or shorter than 32 bytes. Set the Jwt__SigningKey environment variable.");
}

// Off by default: applying migrations is a deliberate step outside the local demo.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateDatabaseAsync();
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCsrfHeader();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

await app.RunAsync();

public partial class Program;
