using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TunariLedger.Infrastructure.Security;

namespace TunariLedger.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity falls back to version 1 in silence when IdentityOptions is not registered.
        if (SchemaVersion != IdentitySchemaVersions.Version2)
        {
            throw new InvalidOperationException(
                "Identity schema version 2 is required. Register the context with AddInfrastructure.");
        }

        base.OnModelCreating(builder);

        builder.HasDefaultSchema("auth");

        builder.Entity<AppUser>(user =>
        {
            user.ToTable("users");
            user.HasIndex(u => u.NormalizedEmail).IsUnique();
            user.Property(u => u.UserName).IsRequired();
            user.Property(u => u.NormalizedUserName).IsRequired();
            user.Property(u => u.Email).IsRequired();
            user.Property(u => u.NormalizedEmail).IsRequired();
        });
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");

        builder.Entity<SecurityEvent>(securityEvent =>
        {
            securityEvent.ToTable("security_events");
            securityEvent.Property(e => e.EventType).HasMaxLength(64);
            securityEvent.Property(e => e.Reason).HasMaxLength(64);
            securityEvent.HasIndex(e => e.OccurredAt);
        });

        builder.UseSnakeCaseNames();
    }
}
