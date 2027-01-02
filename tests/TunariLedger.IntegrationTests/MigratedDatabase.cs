using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TunariLedger.Infrastructure;
using TunariLedger.Infrastructure.Persistence;
using Xunit;

namespace TunariLedger.IntegrationTests;

// Class fixture: each test class gets its own copy of the migrated template.
public sealed class MigratedDatabase(PostgresFixture postgres) : IAsyncLifetime
{
    private ServiceProvider? _services;

    public string ConnectionString { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        ConnectionString = await postgres.CreateMigratedDatabaseAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:Default", ConnectionString)])
            .Build();
        _services = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();
    }

    // The caller disposes the scope, and the scope disposes the context.
    public AsyncServiceScope CreateScope() => _services!.CreateAsyncScope();

    public async ValueTask DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }
    }
}
