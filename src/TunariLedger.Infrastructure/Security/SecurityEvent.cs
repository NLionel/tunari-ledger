using System.Net;

namespace TunariLedger.Infrastructure.Security;

// The factories are the only way to create an event, so an event type, reason or field that is not in
// section 7 of the plan does not compile.
public sealed class SecurityEvent
{
    private SecurityEvent()
    {
    }

    public Guid Id { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string EventType { get; private init; } = "";

    public string? Reason { get; private init; }

    public IPAddress? Ip { get; private init; }

    // No foreign key: history must not depend on the user row.
    public Guid? UserId { get; private init; }

    public static SecurityEvent SignInSucceeded(Guid userId, IPAddress? ip) =>
        new() { EventType = "sign_in_succeeded", UserId = userId, Ip = ip };

    public static SecurityEvent SignInFailedUnknownUser(IPAddress? ip) =>
        new() { EventType = "sign_in_failed", Reason = "unknown_user", Ip = ip };

    public static SecurityEvent SignInFailedWrongPassword(Guid userId, IPAddress? ip) =>
        new() { EventType = "sign_in_failed", Reason = "wrong_password", UserId = userId, Ip = ip };

    public static SecurityEvent SignInFailedLockedOut(Guid userId, IPAddress? ip) =>
        new() { EventType = "sign_in_failed", Reason = "locked_out", UserId = userId, Ip = ip };

    public static SecurityEvent LockoutStarted(Guid userId, IPAddress? ip) =>
        new() { EventType = "lockout_started", UserId = userId, Ip = ip };

    public static SecurityEvent SignInRateLimited(IPAddress? ip) =>
        new() { EventType = "sign_in_rate_limited", Ip = ip };

    public static SecurityEvent SignedOutEverywhere(Guid userId, IPAddress? ip) =>
        new() { EventType = "signed_out_everywhere", UserId = userId, Ip = ip };

    public static SecurityEvent UserCreated(Guid userId) =>
        new() { EventType = "user_created", UserId = userId };

    public static SecurityEvent PasswordReset(Guid userId) =>
        new() { EventType = "password_reset", UserId = userId };

    // The ID takes its time from the same instant, so sorting by ID or by time gives the same order.
    internal void Stamp(DateTimeOffset now)
    {
        OccurredAt = now;
        Id = Guid.CreateVersion7(now);
    }
}
