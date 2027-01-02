using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;
using TunariLedger.Infrastructure.Persistence;

namespace TunariLedger.Infrastructure.Security;

// Sends each event to the log (stdout) and to auth.security_events. See docs/adr/0003-security-events.md.
public sealed class SecurityEventWriter(
    AppDbContext context, IServiceScopeFactory scopes, TimeProvider clock, ILogger<SecurityEventWriter> logger)
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(180);

    // For console commands. The event joins the caller's transaction, and a failure cancels the operation.
    // Call it last, just before the commit: the log line cannot be taken back.
    public async Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
    {
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("WriteAsync needs the transaction of the change it records.");
        }

        securityEvent.Stamp(clock.GetUtcNow());
        await InsertAsync(context, securityEvent, cancellationToken);
        Log(securityEvent);
    }

    // For web requests. It never throws, and it uses its own connection, so a failure cannot break the
    // request's transaction. It takes no cancellation token: a client that disconnects must still be logged.
    public async Task TryWriteAsync(SecurityEvent securityEvent)
    {
        securityEvent.Stamp(clock.GetUtcNow());
        Log(securityEvent);

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await InsertAsync(
                scope.ServiceProvider.GetRequiredService<AppDbContext>(), securityEvent, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Security event {SecurityEventId} was not stored.", securityEvent.Id);
        }
    }

    // One SQL statement, so the insert and the deletion succeed or fail together. It does not use
    // SaveChanges, which would also save the caller's pending changes. SKIP LOCKED leaves a row that
    // another writer is already deleting, instead of waiting for it.
    private static Task InsertAsync(AppDbContext context, SecurityEvent e, CancellationToken cancellationToken)
    {
        var oldest = e.OccurredAt - Retention;
        // Typed here because EF Core sends IPAddress.Loopback, which is a private subclass, as text.
        var ip = new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Inet, Value = (object?)e.Ip ?? DBNull.Value };

        return context.Database.ExecuteSqlAsync(
            $"""
            WITH expired AS (
                DELETE FROM auth.security_events WHERE id IN (
                    SELECT id FROM auth.security_events WHERE occurred_at < {oldest} FOR UPDATE SKIP LOCKED))
            INSERT INTO auth.security_events (id, occurred_at, event_type, reason, ip, user_id)
            VALUES ({e.Id}, {e.OccurredAt}, {e.EventType}, {e.Reason}, {ip}, {e.UserId})
            """,
            cancellationToken);
    }

    // The JSON formatter writes dates without fractions, so the time is formatted here.
    private void Log(SecurityEvent e) => logger.LogInformation(
        "Security event {EventType} {Reason} {Ip} {UserId} {OccurredAt} {SecurityEventId}",
        e.EventType, e.Reason, e.Ip, e.UserId, e.OccurredAt.UtcDateTime.ToString("O"), e.Id);
}
