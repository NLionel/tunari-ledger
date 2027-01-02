using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TunariLedger.Infrastructure.Persistence;
using Xunit;

namespace TunariLedger.IntegrationTests;

// Both classes store the same email. With a shared database, the second one to run would fail.
public sealed class FirstDatabaseIsolationTests(MigratedDatabase database) : DatabaseIsolationTests(database);

public sealed class SecondDatabaseIsolationTests(MigratedDatabase database) : DatabaseIsolationTests(database);

public abstract class DatabaseIsolationTests(MigratedDatabase database) : IClassFixture<MigratedDatabase>
{
    [Fact]
    public async Task A_test_class_starts_without_data_from_another_class()
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(await context.Users.ToListAsync(TestContext.Current.CancellationToken));

        var user = new AppUser
        {
            UserName = "ana@example.com",
            NormalizedUserName = "ANA@EXAMPLE.COM",
            Email = "ana@example.com",
            NormalizedEmail = "ANA@EXAMPLE.COM",
        };
        context.Users.Add(user);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(7, user.Id.Version);
    }
}
