using System.Net;
using Xunit;

namespace TunariLedger.IntegrationTests;

public sealed class HttpsAndProxyTests
{
    private const string Proxy = "10.0.0.5";

    [Theory]
    [InlineData("http://localhost:8080", true)]
    [InlineData("http://LOCALHOST", true)]
    [InlineData("http://127.0.0.1:8080", true)]
    [InlineData("http://[::1]:8080", true)]
    [InlineData("https://ledger.example", true)]
    [InlineData("http://ledger.example", false)]
    [InlineData("http://localhost.ledger.example", false)]
    public async Task Plain_http_is_accepted_only_on_localhost(string address, bool accepted)
    {
        await using var factory = new ApiFactory(("AllowedHosts", "*"));

        var (status, body) = await GetConnectionAsync(factory, address, "192.0.2.1");

        Assert.Equal(accepted ? HttpStatusCode.OK : HttpStatusCode.BadRequest, status);
        Assert.Equal(!accepted, body.Contains("request.https_required", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task By_default_only_localhost_is_an_allowed_host(string? allowedHosts)
    {
        await using var factory = allowedHosts is null ? new ApiFactory() : new ApiFactory(("AllowedHosts", allowedHosts));

        Assert.Equal(HttpStatusCode.OK, (await GetConnectionAsync(factory, "https://localhost", "192.0.2.1")).Status);

        // The framework rejects the host before the pipeline, so there is no error code.
        var (status, body) = await GetConnectionAsync(factory, "https://ledger.example", "192.0.2.1");
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.DoesNotContain("request.", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Proxy:TrustedAddresses", "10.0.0.4; 10.0.0.5")]
    [InlineData("Proxy:TrustedNetworks", "10.0.0.0/24")]
    public async Task Forwarded_headers_count_only_from_a_trusted_proxy(string key, string value)
    {
        await using var factory = new ApiFactory(("AllowedHosts", "ledger.example"), (key, value));

        var trusted = await GetConnectionAsync(factory, "http://ledger.example", Proxy, "198.51.100.7", "https");
        Assert.Equal((HttpStatusCode.OK, "https 198.51.100.7"), trusted);

        var mapped = await GetConnectionAsync(factory, "http://ledger.example", "::ffff:" + Proxy, "198.51.100.7", "https");
        Assert.Equal(trusted, mapped);

        var untrusted = await GetConnectionAsync(factory, "http://ledger.example", "192.0.2.1", "198.51.100.7", "https");
        Assert.Equal(HttpStatusCode.BadRequest, untrusted.Status);
        Assert.Contains("request.https_required", untrusted.Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("192.0.2.1")]
    [InlineData("127.0.0.1")]
    public async Task Without_a_configured_proxy_forwarded_headers_are_ignored(string clientIp)
    {
        await using var factory = new ApiFactory();

        var (_, body) = await GetConnectionAsync(factory, "http://localhost", clientIp, "198.51.100.7", "https");

        Assert.Equal("http " + clientIp, body);
    }

    [Theory]
    [InlineData("1", "10.0.0.6")]
    [InlineData("2", "198.51.100.7")]
    public async Task Forward_limit_sets_how_many_proxies_are_skipped(string limit, string expected)
    {
        await using var factory = new ApiFactory(
            ("Proxy:TrustedNetworks", "10.0.0.0/24"), ("Proxy:ForwardLimit", limit));

        // The first address is written by the client, so it is never reached.
        var (_, body) = await GetConnectionAsync(
            factory, "http://localhost", Proxy, "203.0.113.9, 198.51.100.7, 10.0.0.6");

        Assert.Equal("http " + expected, body);
    }

    [Fact]
    public async Task An_IPv4_client_has_a_single_address_form()
    {
        await using var factory = new ApiFactory();

        var (_, body) = await GetConnectionAsync(factory, "http://localhost", "::ffff:172.19.0.1");

        Assert.Equal("http 172.19.0.1", body);
    }

    [Theory]
    [InlineData("Proxy:TrustedAddresses", "10.0.0.5,10.0.0.6")]
    [InlineData("Proxy:TrustedNetworks", "10.0.0.0/33")]
    [InlineData("Proxy:ForwardLimit", "0")]
    public async Task An_invalid_proxy_setting_stops_the_start(string key, string value)
    {
        var result = await ApiProcess.RunAsync("Host=none", $"--{key}={value}");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains($"The setting {key} is not valid.", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain(value, result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cookies_are_secure_on_plain_http_localhost()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient("http://localhost");

        using var response = await client.GetAsync("/api/test/cookie", TestContext.Current.CancellationToken);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("; secure", cookie, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<(HttpStatusCode Status, string Body)> GetConnectionAsync(
        ApiFactory factory, string address, string clientIp, string? forwardedFor = null, string? forwardedProto = null)
    {
        using var client = factory.CreateClient(address);
        client.DefaultRequestHeaders.Add(ApiFactory.ClientIpHeader, clientIp);
        if (forwardedFor is not null)
        {
            client.DefaultRequestHeaders.Add("X-Forwarded-For", forwardedFor);
        }

        if (forwardedProto is not null)
        {
            client.DefaultRequestHeaders.Add("X-Forwarded-Proto", forwardedProto);
        }

        using var response = await client.GetAsync("/api/test/connection", TestContext.Current.CancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
