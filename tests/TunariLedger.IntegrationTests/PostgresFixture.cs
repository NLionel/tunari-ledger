using Npgsql;
using Testcontainers.PostgreSql;
using TunariLedger.IntegrationTests;
using Xunit;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace TunariLedger.IntegrationTests;

// One container per test run. Compose must use the same image version.
public sealed class PostgresFixture : IAsyncLifetime
{
    private const string TemplateDatabase = "tunari_template";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.7").Build();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(TestContext.Current.CancellationToken);

        var result = await ApiProcess.RunAsync(ConnectionString(TemplateDatabase), "migrate");
        Assert.True(result.ExitCode == 0, result.Output);
    }

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    public Task<string> CreateMigratedDatabaseAsync() => CreateDatabaseAsync(TemplateDatabase);

    public Task<string> CreateEmptyDatabaseAsync() => CreateDatabaseAsync("template0");

    private async Task<string> CreateDatabaseAsync(string template)
    {
        var name = $"test_{Guid.NewGuid():N}";

        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name} TEMPLATE {template}", connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);

        return ConnectionString(name);
    }

    private string ConnectionString(string database) =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = database }.ConnectionString;
}
