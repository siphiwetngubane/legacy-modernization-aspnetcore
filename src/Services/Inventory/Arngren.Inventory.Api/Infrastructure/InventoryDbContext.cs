using Arngren.Inventory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Arngren.Inventory.Api.Infrastructure;

public sealed class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockItem>(entity =>
        {
            entity.ToTable("StockItems");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Sku).HasMaxLength(32).IsRequired();
            entity.HasIndex(s => s.Sku).IsUnique();
            entity.HasIndex(s => s.ProductId).IsUnique();
            entity.Ignore(s => s.QuantityAvailable);
            entity.Ignore(s => s.IsBelowReorderThreshold);

            entity.HasMany(s => s.Movements)
                  .WithOne()
                  .HasForeignKey(m => m.StockItemId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation(s => s.Movements).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("StockMovements");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Reason).HasMaxLength(200).IsRequired();
            entity.Property(m => m.Reference).HasMaxLength(100);
            entity.HasIndex(m => m.OccurredAtUtc);
        });

        base.OnModelCreating(modelBuilder);
    }
}
