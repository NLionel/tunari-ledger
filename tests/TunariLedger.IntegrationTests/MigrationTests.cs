using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TunariLedger.Infrastructure.Persistence;
using Xunit;

namespace TunariLedger.IntegrationTests;

public sealed class MigrationTests(PostgresFixture postgres, MigratedDatabase database) : IClassFixture<MigratedDatabase>
{
    [Fact]
    public async Task Migrate_prepares_an_empty_database_and_can_run_twice()
    {
        var connectionString = await postgres.CreateEmptyDatabaseAsync();
        Assert.Empty(await ReadAsync(connectionString, TablesSql));

        var first = await ApiProcess.RunAsync(connectionString, "migrate");
        Assert.True(first.ExitCode == 0, first.Output);
        var history = await ReadAsync(connectionString, HistorySql);

        var second = await ApiProcess.RunAsync(connectionString, "migrate");
        Assert.True(second.ExitCode == 0, second.Output);

        Assert.Equal(["security_events", "user_claims", "user_logins", "user_tokens", "users"],
            await ReadAsync(connectionString, TablesSql));
        Assert.Single(history);
        Assert.Equal(history, await ReadAsync(connectionString, HistorySql));
    }

    [Fact]
    public async Task Migrate_returns_1_when_the_database_is_unreachable()
    {
        var result = await ApiProcess.RunAsync(
            "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=fictional-secret;Timeout=5", "migrate");

        Assert.Equal(1, result.ExitCode);
        Assert.DoesNotContain("fictional-secret", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Migrate_rejects_arguments_without_repeating_them()
    {
        var result = await ApiProcess.RunAsync(database.ConnectionString, "migrate", "fictional-value");

        Assert.Equal(2, result.ExitCode);
        Assert.DoesNotContain("fictional-value", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Every_name_in_the_auth_schema_is_snake_case()
    {
        var names = await ReadAsync(database.ConnectionString, """
            SELECT table_name || '.' || column_name FROM information_schema.columns WHERE table_schema = 'auth'
            UNION SELECT indexname FROM pg_indexes WHERE schemaname = 'auth'
            UNION SELECT conname FROM pg_constraint WHERE connamespace = 'auth'::regnamespace
            """);

        Assert.Contains("users.normalized_email", names);
        Assert.Contains("security_events.occurred_at", names);
        Assert.All(names, name => Assert.Matches("^[a-z][a-z0-9_.]*$", name));
    }

    [Fact]
    public async Task The_email_index_rejects_a_duplicate()
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Different user names, so only the email index can reject the second user.
        context.Users.AddRange(NewUser("first"), NewUser("second"));
        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync(TestContext.Current.CancellationToken));

        var postgresException = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgresException.SqlState);
        Assert.Equal("ix_users_normalized_email", postgresException.ConstraintName);
    }

    private const string TablesSql =
        "SELECT tablename::text FROM pg_tables WHERE schemaname = 'auth' ORDER BY tablename";

    private const string HistorySql = """SELECT "MigrationId" FROM "__EFMigrationsHistory" """;

    private static AppUser NewUser(string userName) => new()
    {
        UserName = userName,
        NormalizedUserName = userName.ToUpperInvariant(),
        Email = "ana@example.com",
        NormalizedEmail = "ANA@EXAMPLE.COM",
    };

    private static async Task<List<string>> ReadAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        List<string> values = [];
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }
}
