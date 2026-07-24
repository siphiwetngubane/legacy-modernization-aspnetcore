using Arngren.Identity.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Arngren.Identity.Api.Infrastructure;

/// <summary>
/// Identity owns its own database. No other service may read these tables -
/// that isolation is what makes the services independently deployable.
/// </summary>
public sealed class IdentityDbContext : DbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Email).HasMaxLength(256).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
            entity.Property(u => u.PasswordSalt).HasMaxLength(128).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(32).IsRequired();

            // Computed from LockedOutUntilUtc. EF maps get-only properties by
            // convention, and this one has no setter or backing field to
            // materialise into, so it must be ignored explicitly.
            entity.Ignore(u => u.IsLockedOut);
        });

        base.OnModelCreating(modelBuilder);
    }
}
