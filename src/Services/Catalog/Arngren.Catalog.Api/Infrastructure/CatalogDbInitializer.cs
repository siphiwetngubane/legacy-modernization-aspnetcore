using Arngren.Catalog.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Arngren.BuildingBlocks.Common.Extensions;

namespace Arngren.Catalog.Api.Infrastructure;

public static class CatalogDbInitializer
{
    public static async Task InitialiseAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<CatalogDbContext>>();

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            await db.Database.EnsureCreatedAsync();

            if (await db.Categories.AnyAsync())
                return;

            var vehicles = new Category("Mini Vehicles", "mini-vehicles");
            var rc = new Category("Radio Controlled", "radio-controlled");
            var electronics = new Category("Electronics", "electronics");
            var outdoor = new Category("Outdoor & Camping", "outdoor-camping");

            db.Categories.AddRange(vehicles, rc, electronics, outdoor);

            db.Products.AddRange(
                new Product("ARN-MC-049", "Mini Cross 49cc", "Petrol mini motocross bike for ages 12+.", vehicles.Id, 4990m),
                new Product("ARN-ATV-110", "Kids Quad ATV 110cc", "Four-stroke quad with speed limiter and remote kill switch.", vehicles.Id, 9490m),
                new Product("ARN-SCT-800", "Electric Scooter 800W", "36V lithium scooter, 25 km range.", vehicles.Id, 6290m),
                new Product("ARN-HELI-3CH", "RC Helicopter 3.5CH", "Gyro-stabilised indoor helicopter with USB charging.", rc.Id, 899m),
                new Product("ARN-DRN-4K", "Camera Drone 4K", "GPS return-to-home drone with 30 minute flight time.", rc.Id, 3490m),
                new Product("ARN-BUG-1-10", "RC Buggy 1:10 Brushless", "Waterproof brushless buggy, 60 km/h top speed.", rc.Id, 2190m),
                new Product("ARN-PWR-500", "Portable Power Station 500Wh", "Pure sine wave inverter with solar input.", electronics.Id, 5490m),
                new Product("ARN-CAM-TRAIL", "Trail Camera 24MP", "No-glow infrared wildlife camera.", electronics.Id, 1290m),
                new Product("ARN-TNT-4P", "Pop-up Tent 4 Person", "Two-second pitch tent, 3000mm water column.", outdoor.Id, 1590m),
                new Product("ARN-GEN-2200", "Inverter Generator 2200W", "Quiet 4-stroke generator with parallel port.", outdoor.Id, 8990m));

            await db.SaveChangesAsync();
            logger.LogInformation("Catalog database seeded with {Count} products.", 10);
        }
        catch (Exception ex)
        {
            StartupDiagnostics.ReportDatabaseFailure(logger, "Catalog", ex);
        }
    }
}
