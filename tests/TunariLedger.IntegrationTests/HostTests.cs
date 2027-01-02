using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TunariLedger.IntegrationTests;

public sealed class HostTests
{
    [Fact]
    public async Task Unknown_api_route_returns_404()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/does-not-exist", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
