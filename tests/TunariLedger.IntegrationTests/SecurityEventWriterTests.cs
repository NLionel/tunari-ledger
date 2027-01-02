using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TunariLedger.Infrastructure.Persistence;
using TunariLedger.Infrastructure.Security;
using Xunit;

namespace TunariLedger.IntegrationTests;

public sealed class SecurityEventWriterTests(MigratedDatabase database, PostgresFixture postgres)
    : IClassFixture<MigratedDatabase>
{
    private const string UnreachableDatabase =
        "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=fictional-secret";

    private static readonly IPAddress Ip = IPAddress.Parse("192.0.2.7");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_web_request_sends_the_same_event_to_stdout_and_to_the_table()
    {
        await using var factory = NewFactory(database.ConnectionString);
        // Away from the real time, so the test fails if any part uses the real clock.
        factory.Clock.Advance(TimeSpan.FromDays(3));

        await SendWebEventAsync(factory, "2001:db8::7");

        var line = Assert.Single(EventLines(factory));
        var id = line.GetProperty("SecurityEventId").GetGuid();
        var row = Assert.Single(await RowsAsync(factory, id));
        Assert.Equal(("sign_in_failed", "unknown_user", IPAddress.Parse("2001:db8::7"), (Guid?)null),
            (row.EventType, row.Reason, row.Ip, row.UserId));
        Assert.Equal("sign_in_failed", line.GetProperty("EventType").GetString());
        Assert.Equal("unknown_user", line.GetProperty("Reason").GetString());
        Assert.Equal("2001:db8::7", line.GetProperty("Ip").GetString());
        Assert.Equal(JsonValueKind.Null, line.GetProperty("UserId").ValueKind);

        // The trace ID links the event with the other log lines of its request.
        Assert.Contains(factory.Logs.Lines, text =>
            text.Contains(id.ToString(), StringComparison.Ordinal) && text.Contains("\"TraceId\":", StringComparison.Ordinal));

        // PostgreSQL stores microseconds, and the clock has a finer precision.
        var now = factory.Clock.GetUtcNow();
        Assert.Equal(now, row.OccurredAt, TimeSpan.FromMicroseconds(1));
        Assert.Equal(now, DateTimeOffset.ParseExact(
            line.GetProperty("OccurredAt").GetString()!, "O", CultureInfo.InvariantCulture));
        Assert.Equal(7, id.Version);
        Assert.Equal(now.ToUnixTimeMilliseconds(), Convert.ToInt64(id.ToString("N")[..12], 16));
    }

    [Fact]
    public async Task Every_form_of_address_is_stored()
    {
        await using var factory = NewFactory(database.ConnectionString);

        // Loopback is a private subclass of IPAddress, and an IPv6 address can carry a zone.
        foreach (var ip in (IPAddress?[])[null, IPAddress.Loopback, IPAddress.IPv6Loopback, IPAddress.Parse("fe80::1%3")])
        {
            var securityEvent = SecurityEvent.SignInSucceeded(Guid.NewGuid(), ip);
            await TryWriteAsync(factory, securityEvent);

            var row = Assert.Single(await RowsAsync(factory, securityEvent.Id));
            Assert.Equal(ip?.GetAddressBytes(), row.Ip?.GetAddressBytes());
            Assert.Equal(securityEvent.UserId, row.UserId);
        }
    }

    [Fact]
    public async Task The_next_event_deletes_those_older_than_180_days()
    {
        await using var factory = NewFactory(database.ConnectionString);
        var first = SecurityEvent.SignInRateLimited(Ip);
        await TryWriteAsync(factory, first);

        // Exactly 180 days is not older than 180 days.
        factory.Clock.Advance(TimeSpan.FromDays(180));
        var second = SecurityEvent.SignInRateLimited(Ip);
        await TryWriteAsync(factory, second);
        Assert.Equal(2, (await RowsAsync(factory, first.Id, second.Id)).Count);

        factory.Clock.Advance(TimeSpan.FromMilliseconds(1));
        var third = SecurityEvent.SignInRateLimited(Ip);
        await TryWriteAsync(factory, third);

        var rows = await RowsAsync(factory, first.Id, second.Id, third.Id);
        Assert.Equal([second.Id, third.Id], rows.Select(row => row.Id));
    }

    [Fact]
    public async Task An_old_event_locked_by_another_writer_does_not_delay_a_new_one()
    {
        await using var factory = NewFactory(database.ConnectionString);
        var old = SecurityEvent.SignInRateLimited(Ip);
        await TryWriteAsync(factory, old);
        factory.Clock.Advance(TimeSpan.FromDays(181));

        await using var other = factory.Services.CreateAsyncScope();
        var otherContext = other.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await otherContext.Database.BeginTransactionAsync(Cancellation);
        await otherContext.SecurityEvents.Where(e => e.Id == old.Id).ExecuteDeleteAsync(Cancellation);

        // The lock is held until this test ends, so a writer that waits for it never stores its event.
        var recent = SecurityEvent.SignInRateLimited(Ip);
        await TryWriteAsync(factory, recent);

        Assert.Single(await RowsAsync(factory, recent.Id));
    }

    [Fact]
    public async Task A_failed_insert_is_logged_and_does_not_break_a_web_request()
    {
        string[] databases = [UnreachableDatabase, await CreateDatabaseWithoutEventsTableAsync()];
        foreach (var connectionString in databases)
        {
            await using var factory = NewFactory(connectionString);

            await SendWebEventAsync(factory, "192.0.2.7");

            var line = Assert.Single(EventLines(factory));
            var id = line.GetProperty("SecurityEventId").GetString()!;
            Assert.Single(factory.Logs.Lines, text =>
                text.Contains($"Security event {id} was not stored.", StringComparison.Ordinal));
            var password = new NpgsqlConnectionStringBuilder(connectionString).Password!;
            Assert.DoesNotContain(factory.Logs.Lines, text => text.Contains(password, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task A_failed_web_event_does_not_break_the_transaction_of_the_request()
    {
        await using var factory = NewFactory(await CreateDatabaseWithoutEventsTableAsync());
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);

        await scope.ServiceProvider.GetRequiredService<SecurityEventWriter>()
            .TryWriteAsync(SecurityEvent.SignedOutEverywhere(Guid.NewGuid(), Ip));

        context.Users.Add(NewUser("web"));
        await context.SaveChangesAsync(Cancellation);
        await transaction.CommitAsync(Cancellation);
        Assert.True(await UserExistsAsync(factory, "web"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_console_event_is_stored_only_if_its_operation_commits(bool commit)
    {
        await using var factory = NewFactory(database.ConnectionString);
        var userName = $"console-{commit}";
        var user = NewUser(userName);
        SecurityEvent created;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
            context.Users.Add(user);
            await context.SaveChangesAsync(Cancellation);
            created = SecurityEvent.UserCreated(user.Id);
            await scope.ServiceProvider.GetRequiredService<SecurityEventWriter>().WriteAsync(created, Cancellation);
            if (commit)
            {
                await transaction.CommitAsync(Cancellation);
            }
        }

        Assert.Equal(commit ? 1 : 0, (await RowsAsync(factory, created.Id)).Count);
        Assert.Equal(commit, await UserExistsAsync(factory, userName));
    }

    [Fact]
    public async Task A_console_event_does_not_save_other_pending_changes()
    {
        await using var factory = NewFactory(database.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        context.Users.Add(NewUser("pending"));

        await scope.ServiceProvider.GetRequiredService<SecurityEventWriter>()
            .WriteAsync(SecurityEvent.PasswordReset(Guid.NewGuid()), Cancellation);
        await transaction.CommitAsync(Cancellation);

        Assert.False(await UserExistsAsync(factory, "pending"));
        Assert.Equal(EntityState.Added, Assert.Single(context.ChangeTracker.Entries()).State);
    }

    [Fact]
    public async Task A_failed_console_event_cancels_the_operation_and_leaves_the_context_usable()
    {
        await using var factory = NewFactory(await CreateDatabaseWithoutEventsTableAsync());
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var writer = scope.ServiceProvider.GetRequiredService<SecurityEventWriter>();

        await using (await context.Database.BeginTransactionAsync(Cancellation))
        {
            context.Users.Add(NewUser("cancelled"));
            await context.SaveChangesAsync(Cancellation);
            await Assert.ThrowsAsync<PostgresException>(
                () => writer.WriteAsync(SecurityEvent.UserCreated(Guid.NewGuid()), Cancellation));
        }

        Assert.Empty(EventLines(factory));
        Assert.False(await UserExistsAsync(factory, "cancelled"));

        context.ChangeTracker.Clear();
        context.Users.Add(NewUser("after"));
        await context.SaveChangesAsync(Cancellation);
        Assert.True(await UserExistsAsync(factory, "after"));
    }

    [Fact]
    public async Task A_console_event_needs_a_transaction()
    {
        await using var factory = NewFactory(database.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        var writer = scope.ServiceProvider.GetRequiredService<SecurityEventWriter>();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => writer.WriteAsync(SecurityEvent.PasswordReset(Guid.NewGuid()), Cancellation));

        Assert.Empty(EventLines(factory));
    }

    [Fact]
    public async Task The_real_process_writes_one_JSON_object_per_line()
    {
        var result = await ApiProcess.RunAsync(database.ConnectionString, "migrate");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.NotEmpty(lines);
        Assert.All(lines, line =>
        {
            using var json = JsonDocument.Parse(line);
            Assert.EndsWith("Z", json.RootElement.GetProperty("Timestamp").GetString(), StringComparison.Ordinal);
        });
    }

    private static ApiFactory NewFactory(string connectionString) => new(("ConnectionStrings:Default", connectionString));

    private async Task<string> CreateDatabaseWithoutEventsTableAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabaseAsync();
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Cancellation);
        await using var command = new NpgsqlCommand("DROP TABLE auth.security_events", connection);
        await command.ExecuteNonQueryAsync(Cancellation);
        return connectionString;
    }

    private static async Task SendWebEventAsync(ApiFactory factory, string clientIp)
    {
        using var client = factory.CreateClient("https://localhost");
        client.DefaultRequestHeaders.Add(ApiFactory.ClientIpHeader, clientIp);
        using var response = await client.GetAsync("/api/test/security-event", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("completed", await response.Content.ReadAsStringAsync(Cancellation));
    }

    private static async Task TryWriteAsync(ApiFactory factory, SecurityEvent securityEvent)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SecurityEventWriter>().TryWriteAsync(securityEvent);
    }

    private static List<JsonElement> EventLines(ApiFactory factory) =>
    [
        .. factory.Logs.Lines
            .Select(line => JsonSerializer.Deserialize<JsonElement>(line).GetProperty("State"))
            .Where(state => state.TryGetProperty("EventType", out _)),
    ];

    // Other tests in this class share the database, so each test reads only its own events.
    private static async Task<List<SecurityEvent>> RowsAsync(ApiFactory factory, params Guid[] ids)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().SecurityEvents
            .Where(e => ids.Contains(e.Id)).OrderBy(e => e.Id).ToListAsync(Cancellation);
    }

    private static async Task<bool> UserExistsAsync(ApiFactory factory, string userName)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users
            .AnyAsync(user => user.UserName == userName, Cancellation);
    }

    private static AppUser NewUser(string userName) => new()
    {
        UserName = userName,
        NormalizedUserName = userName.ToUpperInvariant(),
        Email = $"{userName}@example.com",
        NormalizedEmail = $"{userName}@example.com".ToUpperInvariant(),
    };
}
