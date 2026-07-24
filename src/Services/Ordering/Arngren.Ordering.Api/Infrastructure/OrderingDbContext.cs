using Arngren.Ordering.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Arngren.Ordering.Api.Infrastructure;

public sealed class OrderingDbContext : DbContext
{
    public OrderingDbContext(DbContextOptions<OrderingDbContext> options) : base(options) { }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.ShippingAddress).HasMaxLength(400).IsRequired();
            entity.Property(o => o.TotalAmount).HasPrecision(18, 2);
            entity.Property(o => o.StatusReason).HasMaxLength(400);
            entity.Property(o => o.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(o => o.CustomerId);
            entity.HasIndex(o => o.CreatedAtUtc);

            entity.HasMany(o => o.Items)
                  .WithOne()
                  .HasForeignKey(i => i.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Sku).HasMaxLength(32).IsRequired();
            entity.Property(i => i.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(i => i.UnitPrice).HasPrecision(18, 2);
            entity.Ignore(i => i.LineTotal);
        });

        base.OnModelCreating(modelBuilder);
    }
}
