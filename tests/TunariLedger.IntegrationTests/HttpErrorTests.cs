using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace TunariLedger.IntegrationTests;

public sealed class HttpErrorTests
{
    [Theory]
    [InlineData("GET", "/api")]
    [InlineData("GET", "/api/does-not-exist")]
    [InlineData("GET", "/API/does-not-exist")]
    [InlineData("GET", "/api/does-not-exist.js")]
    [InlineData("POST", "/api/does-not-exist")]
    [InlineData("DELETE", "/api/does-not-exist")]
    public async Task Unknown_api_route_returns_a_404_problem(string method, string path)
    {
        await using var factory = new ApiFactory();

        await AssertProblemAsync(factory, new HttpRequestMessage(new HttpMethod(method), path), 404, "request.not_found");
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Unhandled_error_returns_500_without_details(string environment)
    {
        await using var factory = new ApiFactory(("environment", environment));

        // AssertProblemAsync compares every member, so any extra detail fails the test.
        await AssertProblemAsync(
            factory, new HttpRequestMessage(HttpMethod.Get, "/api/test/throw"), 500, "server.unexpected");
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Malformed_body_returns_400_in_every_environment(string environment)
    {
        await using var factory = new ApiFactory(("environment", environment));
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/test/body")
        {
            Content = new StringContent("""{"number":"fictional-secret"}""", Encoding.UTF8, "application/json"),
        };

        await AssertProblemAsync(factory, request, 400, "request.invalid");
    }

    [Fact]
    public async Task Other_client_errors_keep_their_status_and_use_the_generic_code()
    {
        await using var factory = new ApiFactory();

        await AssertProblemAsync(
            factory, new HttpRequestMessage(HttpMethod.Get, "/api/test/body"), 405, "request.invalid");
        await AssertProblemAsync(
            factory,
            new HttpRequestMessage(HttpMethod.Post, "/api/test/body") { Content = new StringContent("text") },
            415,
            "request.invalid");
        await AssertProblemAsync(
            factory, new HttpRequestMessage(HttpMethod.Get, "/api/test/throw-bad-request"), 413, "request.invalid");
    }

    private static async Task AssertProblemAsync(ApiFactory factory, HttpRequestMessage request, int status, string code)
    {
        using var client = factory.CreateClient("https://localhost");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode)status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var problem = JsonDocument.Parse(body);
        Assert.Equal(
            ["code", "status", "title", "type"],
            problem.RootElement.EnumerateObject().Select(member => member.Name).Order(StringComparer.Ordinal));
        Assert.Equal(code, problem.RootElement.GetProperty("code").GetString());
        Assert.Equal(status, problem.RootElement.GetProperty("status").GetInt32());
        Assert.DoesNotContain("fictional-secret", body, StringComparison.Ordinal);
    }
}
