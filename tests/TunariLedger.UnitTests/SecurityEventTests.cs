using System.Net;
using TunariLedger.Infrastructure.Security;
using Xunit;

namespace TunariLedger.UnitTests;

public sealed class SecurityEventTests
{
    private static readonly Guid User = Guid.Parse("0198f0a0-0000-7000-8000-000000000001");
    private static readonly IPAddress Ip = IPAddress.Parse("192.0.2.1");

    // The table in section 7 of the plan.
    [Fact]
    public void Events_match_the_plan()
    {
        (string, string?, Guid?, IPAddress?)[] expected =
        [
            ("sign_in_succeeded", null, User, Ip),
            ("sign_in_failed", "unknown_user", null, Ip),
            ("sign_in_failed", "wrong_password", User, Ip),
            ("sign_in_failed", "locked_out", User, Ip),
            ("lockout_started", null, User, Ip),
            ("sign_in_rate_limited", null, null, Ip),
            ("signed_out_everywhere", null, User, Ip),
            ("user_created", null, User, null),
            ("password_reset", null, User, null),
        ];

        SecurityEvent[] actual =
        [
            SecurityEvent.SignInSucceeded(User, Ip),
            SecurityEvent.SignInFailedUnknownUser(Ip),
            SecurityEvent.SignInFailedWrongPassword(User, Ip),
            SecurityEvent.SignInFailedLockedOut(User, Ip),
            SecurityEvent.LockoutStarted(User, Ip),
            SecurityEvent.SignInRateLimited(Ip),
            SecurityEvent.SignedOutEverywhere(User, Ip),
            SecurityEvent.UserCreated(User),
            SecurityEvent.PasswordReset(User),
        ];

        Assert.Equal(expected, actual.Select(e => (e.EventType, e.Reason, e.UserId, e.Ip)));
    }

    [Fact]
    public void An_event_cannot_be_created_or_changed_from_outside()
    {
        Assert.Empty(typeof(SecurityEvent).GetConstructors());
        Assert.All(typeof(SecurityEvent).GetProperties(), property => Assert.Null(property.GetSetMethod()));
    }
}
