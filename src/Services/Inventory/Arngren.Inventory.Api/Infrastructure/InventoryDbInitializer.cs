using Arngren.Inventory.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Arngren.BuildingBlocks.Common.Extensions;

namespace Arngren.Inventory.Api.Infrastructure;

public static class InventoryDbInitializer
{
    /// <summary>
    /// Seeds opening balances for the SKUs that Catalog ships with. SKU is the
    /// correlation key between the two services, so the local ProductId is only a
    /// placeholder until the real ProductCreated event arrives.
    /// </summary>
    public static async Task InitialiseAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<InventoryDbContext>>();

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await db.Database.EnsureCreatedAsync();

            if (await db.StockItems.AnyAsync())
                return;

            var openingBalances = new (string Sku, int Quantity, int Threshold)[]
            {
                ("ARN-MC-049", 12, 3),
                ("ARN-ATV-110", 6, 2),
                ("ARN-SCT-800", 25, 5),
                ("ARN-HELI-3CH", 80, 10),
                ("ARN-DRN-4K", 18, 4),
                ("ARN-BUG-1-10", 34, 6),
                ("ARN-PWR-500", 9, 3),
                ("ARN-CAM-TRAIL", 41, 8),
                ("ARN-TNT-4P", 60, 10),
                ("ARN-GEN-2200", 4, 2)
            };

            foreach (var (sku, quantity, threshold) in openingBalances)
                db.StockItems.Add(new StockItem(Guid.NewGuid(), sku, quantity, threshold));

            await db.SaveChangesAsync();
            logger.LogInformation("Inventory database seeded with {Count} stock records.", openingBalances.Length);
        }
        catch (Exception ex)
        {
            StartupDiagnostics.ReportDatabaseFailure(logger, "Inventory", ex);
        }
    }
}
