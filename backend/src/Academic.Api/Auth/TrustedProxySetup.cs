using Microsoft.AspNetCore.HttpOverrides;

namespace Academic.Api.Auth;

internal static class TrustedProxySetup
{
    /// <summary>
    /// Takes the client address from <c>X-Forwarded-For</c> only when a trusted proxy sends it: the
    /// loopback by default, plus the networks listed in <c>ForwardedHeaders:TrustedNetworks</c>.
    /// </summary>
    public static IServiceCollection AddTrustedProxy(this IServiceCollection services)
    {
        services.AddOptions<ForwardedHeadersOptions>().Configure<IConfiguration>((options, configuration) =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            foreach (var network in configuration.GetSection("ForwardedHeaders:TrustedNetworks").GetChildren())
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network.Value!));
            }
        });

        return services;
    }
}
