using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Diagnostics;

namespace TunariLedger.Api.Http;

internal static class HttpPipeline
{
    private static readonly string[] LocalHosts = ["localhost", "127.0.0.1", "[::1]"];

    public static void AddHttpPipeline(this WebApplicationBuilder builder)
    {
        // Without a value, the framework accepts every host.
        if (string.IsNullOrWhiteSpace(builder.Configuration["AllowedHosts"]))
        {
            builder.Configuration["AllowedHosts"] = string.Join(';', LocalHosts);
        }
    }

    // The order matters: see section 6 of the plan. Rate limiter, authentication, authorization and
    // anti-forgery go after UseRouting, in that order.
    public static void UseHttpPipeline(this WebApplication app)
    {
        if (TrustedProxies.Read(app.Configuration) is { } forwardedHeaders)
        {
            app.UseForwardedHeaders(forwardedHeaders);
        }

        app.Use(UseSingleAddressForm);
        app.UseExceptionHandler(error => error.Run(WriteUnhandledError));
        app.UseStatusCodePages(context =>
            ApiProblem.WriteAsync(context.HttpContext, context.HttpContext.Response.StatusCode));
        app.Use(RequireHttps);
        app.UseCookiePolicy(new CookiePolicyOptions { Secure = CookieSecurePolicy.Always });
        app.Use(ServeIndexForPages);
        app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = file => SetCacheControl(file.Context, file.File.Name) });
        app.UseRouting();
    }

    // Docker reports IPv4 clients as ::ffff:172.19.0.1. Each client must have one form in limits and logs.
    private static Task UseSingleAddressForm(HttpContext context, RequestDelegate next)
    {
        if (context.Connection.RemoteIpAddress is { IsIPv4MappedToIPv6: true } address)
        {
            context.Connection.RemoteIpAddress = address.MapToIPv4();
        }

        return next(context);
    }

    private static Task WriteUnhandledError(HttpContext context) =>
        // Some client errors arrive as exceptions: a body that is too large or, in Development, a malformed one.
        context.Features.Get<IExceptionHandlerFeature>()?.Error is BadHttpRequestException badRequest
            ? ApiProblem.WriteAsync(context, badRequest.StatusCode)
            : ApiProblem.WriteAsync(context, StatusCodes.Status500InternalServerError);

    private static Task RequireHttps(HttpContext context, RequestDelegate next) =>
        context.Request.IsHttps || LocalHosts.Contains(context.Request.Host.Host, StringComparer.OrdinalIgnoreCase)
            ? next(context)
            : ApiProblem.WriteAsync(context, StatusCodes.Status400BadRequest, ErrorCodes.HttpsRequired);

    // Angular resolves every page address. A path with an extension is a file, so a missing file stays a 404.
    private static Task ServeIndexForPages(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if ((HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
            && !request.Path.StartsWithSegments("/api")
            && !Path.HasExtension(request.Path))
        {
            request.Path = "/index.html";
        }

        return next(context);
    }

    // Only names with a content hash from the Angular build, such as main-5Q7XK2AB.js, never change.
    private static void SetCacheControl(HttpContext context, string fileName) =>
        context.Response.Headers.CacheControl = Regex.IsMatch(fileName, "-[A-Z0-9]{8}[.](js|css)$")
            ? "public, max-age=31536000, immutable"
            : "no-cache";
}
