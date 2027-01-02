using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace TunariLedger.Api.Http;

internal static class TrustedProxies
{
    // Returns null when no proxy is trusted. The framework trusts every address when both lists are empty,
    // so the middleware must not run in that case.
    public static ForwardedHeadersOptions? Read(IConfiguration configuration)
    {
        var addresses = Values(configuration, "Proxy:TrustedAddresses");
        var networks = Values(configuration, "Proxy:TrustedNetworks");
        var forwardLimit = ReadForwardLimit(configuration);

        if (addresses.Length + networks.Length == 0)
        {
            return null;
        }

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = forwardLimit,
        };
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();

        foreach (var text in addresses)
        {
            options.KnownProxies.Add(IPAddress.TryParse(text, out var address)
                ? address
                : throw Invalid("Proxy:TrustedAddresses", "IP addresses separated by semicolons"));
        }

        foreach (var text in networks)
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.TryParse(text, out var network)
                ? network
                : throw Invalid("Proxy:TrustedNetworks", "networks such as 172.20.0.0/16, separated by semicolons"));
        }

        return options;
    }

    private static int ReadForwardLimit(IConfiguration configuration)
    {
        var text = configuration["Proxy:ForwardLimit"];
        if (string.IsNullOrWhiteSpace(text))
        {
            return 1;
        }

        return int.TryParse(text, out var limit) && limit > 0
            ? limit
            : throw Invalid("Proxy:ForwardLimit", "a whole number greater than zero");
    }

    private static string[] Values(IConfiguration configuration, string key) =>
        (configuration[key] ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static InvalidOperationException Invalid(string key, string expected) =>
        new($"The setting {key} is not valid. Expected: {expected}.");
}
