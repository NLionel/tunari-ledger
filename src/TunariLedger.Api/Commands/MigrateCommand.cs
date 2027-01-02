using Microsoft.EntityFrameworkCore;
using TunariLedger.Infrastructure.Persistence;

namespace TunariLedger.Api.Commands;

internal static class MigrateCommand
{
    public const string Verb = "migrate";

    public static async Task<int> RunAsync(IServiceProvider services, string[] arguments)
    {
        if (arguments.Length > 0)
        {
            // The values are not repeated: an argument could hold a secret.
            await Console.Error.WriteLineAsync("Usage: migrate (no arguments)");
            return 2;
        }

        await using var scope = services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        try
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            logger.LogInformation("The database is up to date.");
            return 0;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The database migration failed.");
            return 1;
        }
    }
}
