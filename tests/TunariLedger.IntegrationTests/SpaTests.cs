using System.Net;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace TunariLedger.IntegrationTests;

// Serves a fictional build: the Angular output reaches the backend only in the Docker image.
public sealed class SpaTests : IDisposable
{
    private const string Index = "<!doctype html><title>test index</title>";

    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("tunari-ledger-");

    public SpaTests()
    {
        File.WriteAllText(Path.Combine(_webRoot.FullName, "index.html"), Index);
        File.WriteAllText(Path.Combine(_webRoot.FullName, "main-5Q7XK2AB.js"), "// test");
        File.WriteAllText(Path.Combine(_webRoot.FullName, "favicon.svg"), "<svg/>");
        _webRoot.CreateSubdirectory("i18n");
        File.WriteAllText(Path.Combine(_webRoot.FullName, "i18n", "en.json"), "{}");
    }

    public void Dispose() => _webRoot.Delete(recursive: true);

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/sign-in?returnUrl=%2F")]
    [InlineData("/accounts/1/edit")]
    [InlineData("/apiary")]
    public async Task A_page_address_returns_the_index_without_caching(string path)
    {
        var (status, body, cacheControl) = await SendAsync(HttpMethod.Get, path);

        Assert.Equal((HttpStatusCode.OK, Index, "no-cache"), (status, body, cacheControl));
    }

    [Theory]
    [InlineData("/i18n/en.json", "no-cache")]
    [InlineData("/favicon.svg", "no-cache")]
    [InlineData("/main-5Q7XK2AB.js", "public, max-age=31536000, immutable")]
    public async Task Only_files_with_a_hash_are_cached(string path, string expected)
    {
        var (status, _, cacheControl) = await SendAsync(HttpMethod.Get, path);

        Assert.Equal((HttpStatusCode.OK, expected), (status, cacheControl));
    }

    [Theory]
    [InlineData("GET", "/api/does-not-exist")]
    [InlineData("GET", "/main-MISSING1.js")]
    [InlineData("POST", "/sign-in")]
    public async Task Everything_else_returns_404_and_never_the_index(string method, string path)
    {
        var (status, body, _) = await SendAsync(new HttpMethod(method), path);

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Contains("request.not_found", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_an_index_pages_return_404_and_the_api_still_answers()
    {
        File.Delete(Path.Combine(_webRoot.FullName, "index.html"));

        var page = await SendAsync(HttpMethod.Get, "/");
        Assert.Equal(HttpStatusCode.NotFound, page.Status);
        Assert.Contains("request.not_found", page.Body, StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/test/connection")).Status);
    }

    private async Task<(HttpStatusCode Status, string Body, string? CacheControl)> SendAsync(HttpMethod method, string path)
    {
        await using var factory = new ApiFactory((WebHostDefaults.WebRootKey, _webRoot.FullName));
        using var client = factory.CreateClient("https://localhost");
        using var request = new HttpRequestMessage(method, path);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        return (
            response.StatusCode,
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken),
            response.Headers.TryGetValues("Cache-Control", out var values) ? string.Join(", ", values) : null);
    }
}
