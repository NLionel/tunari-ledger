namespace TunariLedger.Api.Http;

// The API contract (plan, section 5). The UI translates each code with the key errors.{code} in en.json.
public static class ErrorCodes
{
    public const string RequestInvalid = "request.invalid";
    public const string HttpsRequired = "request.https_required";
    public const string NotFound = "request.not_found";
    public const string AntiforgeryInvalid = "auth.antiforgery_invalid";
    public const string InvalidCredentials = "auth.invalid_credentials";
    public const string SessionRequired = "auth.session_required";
    public const string TooManyAttempts = "auth.too_many_attempts";
    public const string Unexpected = "server.unexpected";
}
