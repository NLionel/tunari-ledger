namespace TunariLedger.Api.Http;

internal static class ApiProblem
{
    // AddProblemDetails is not registered on purpose: it would add traceId to the body.
    public static Task WriteAsync(HttpContext context, int status, string code) =>
        TypedResults.Problem(statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code })
            .ExecuteAsync(context);

    // For errors that reach the end of the pipeline without a body, such as 404, 405 and 415 from routing.
    public static Task WriteAsync(HttpContext context, int status) => WriteAsync(context, status, status switch
    {
        StatusCodes.Status404NotFound => ErrorCodes.NotFound,
        >= StatusCodes.Status500InternalServerError => ErrorCodes.Unexpected,
        _ => ErrorCodes.RequestInvalid,
    });
}
