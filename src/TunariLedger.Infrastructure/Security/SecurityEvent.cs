using System.Net;

namespace TunariLedger.Infrastructure.Security;

public sealed class SecurityEvent
{
    public Guid Id { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required string EventType { get; init; }

    public string? Reason { get; init; }

    public IPAddress? Ip { get; init; }

    // No foreign key: history must not depend on the user row.
    public Guid? UserId { get; init; }
}
