using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace TunariLedger.Infrastructure.Persistence;

internal static class SnakeCaseNames
{
    // Call last in OnModelCreating. Table names must already be set, because
    // the default names of keys, foreign keys and indexes derive from them.
    public static void UseSnakeCaseNames(this ModelBuilder builder)
    {
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
            }
        }

        // Second pass: default names include the columns of related entities.
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            foreach (var key in entity.GetKeys())
            {
                key.SetName(key.GetDefaultName()!.ToLowerInvariant());
            }

            foreach (var foreignKey in entity.GetForeignKeys())
            {
                foreignKey.SetConstraintName(foreignKey.GetDefaultName()!.ToLowerInvariant());
            }

            foreach (var index in entity.GetIndexes())
            {
                index.SetDatabaseName(index.GetDefaultDatabaseName()!.ToLowerInvariant());
            }
        }
    }
}
