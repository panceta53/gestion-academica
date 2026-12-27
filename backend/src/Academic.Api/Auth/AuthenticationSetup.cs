using System.Globalization;
using Academic.Application.Auth;
using Academic.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Academic.Api.Auth;

internal static class AuthenticationSetup
{
    public static IServiceCollection AddSessionAuthentication(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = jwt.Value.CreateValidationParameters();
                bearer.Events = new JwtBearerEvents
                {
                    OnMessageReceived = ReadCookie,
                    OnTokenValidated = LoadAccountAsync,
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        return WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized, "Sesión no válida.");
                    },
                    OnForbidden = context => WriteProblemAsync(
                        context.HttpContext, StatusCodes.Status403Forbidden, "No tiene permisos para realizar esta acción."),
                };
            });

        // Every endpoint needs a session unless it says otherwise. A request that matches no endpoint
        // passes, so that it still answers 404.
        services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder()
            .RequireAssertion(context =>
                context.User.Identity?.IsAuthenticated == true
                || context.Resource is HttpContext http && http.GetEndpoint() is null)
            .Build());

        return services;
    }

    // The cookie is the only source of the token: without it the Authorization header is ignored too.
    // An anonymous endpoint needs no session, so it must not depend on the database that loads one.
    private static Task ReadCookie(MessageReceivedContext context)
    {
        var anonymous = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;
        context.Token = anonymous ? null : context.Request.Cookies[SessionCookie.Name];
        if (string.IsNullOrEmpty(context.Token))
        {
            context.NoResult();
        }

        return Task.CompletedTask;
    }

    // RN-16: a deactivated user, or a changed role, takes effect on the next request.
    private static async Task LoadAccountAsync(TokenValidatedContext context)
    {
        var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        var account = int.TryParse(subject, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? await context.HttpContext.RequestServices.GetRequiredService<IUserAccounts>()
                .FindByIdAsync(id, context.HttpContext.RequestAborted)
            : null;

        if (account is not { IsActive: true })
        {
            context.Fail("The user of the session is not active.");
            return;
        }

        context.Principal = HttpCurrentUser.CreatePrincipal(account, context.Scheme.Name);
    }

    private static Task WriteProblemAsync(HttpContext context, int status, string detail) =>
        Results.Problem(detail, statusCode: status).ExecuteAsync(context);
}
