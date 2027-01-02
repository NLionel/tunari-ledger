using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using TunariLedger.Infrastructure.Security;

namespace TunariLedger.IntegrationTests;

// Runs the real pipeline with settings, a client IP and routes that exist only in tests.
internal sealed class ApiFactory(params (string Key, string Value)[] settings) : WebApplicationFactory<Program>
{
    // The test server has no client IP, and forwarded headers are always trusted without one.
    public const string ClientIpHeader = "Test-Client-Ip";

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public CapturedLogs Logs => Services.GetRequiredService<CapturedLogs>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IStartupFilter, TestPipeline>();
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<CapturedLogs>();
            services.AddSingleton<ILoggerProvider>(provider => provider.GetRequiredService<CapturedLogs>());
        });
    }

    public HttpClient CreateClient(string baseAddress) =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(baseAddress),
            AllowAutoRedirect = false,
        });

    private sealed class TestPipeline : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress =
                    IPAddress.Parse(context.Request.Headers[ClientIpHeader].FirstOrDefault() ?? "192.0.2.1");
                return following(context);
            });

            next(app);

            // The app calls these only when none of its own endpoints matched, inside its error handling.
            app.Map("/api/test/throw", branch => branch.Run(_ =>
                throw new InvalidOperationException("fictional-secret")));
            app.Map("/api/test/throw-bad-request", branch => branch.Run(_ =>
                throw new BadHttpRequestException("fictional-secret", StatusCodes.Status413PayloadTooLarge)));
            app.Map("/api/test/connection", branch => branch.Run(context =>
                context.Response.WriteAsync($"{context.Request.Scheme} {context.Connection.RemoteIpAddress}")));
            app.Map("/api/test/cookie", branch => branch.Run(context =>
            {
                context.Response.Cookies.Append("test", "value");
                return Task.CompletedTask;
            }));
            app.Map("/api/test/security-event", branch => branch.Run(async context =>
            {
                var writer = context.RequestServices.GetRequiredService<SecurityEventWriter>();
                await writer.TryWriteAsync(SecurityEvent.SignInFailedUnknownUser(context.Connection.RemoteIpAddress));
                await context.Response.WriteAsync("completed");
            }));
            app.UseRouting();
            app.UseEndpoints(endpoints => endpoints.MapPost("/api/test/body", (Body body) => body.Number));
        };
    }

    private sealed record Body(int Number);
}
