using Arngren.BuildingBlocks.Common.Security;
using Arngren.Identity.Api.Application;
using Arngren.Identity.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Arngren.BuildingBlocks.Common.Extensions;

namespace Arngren.Identity.Api.Infrastructure;

public static class IdentityDbInitializer
{
    public static async Task InitialiseAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILogger<IdentityDbContext>>();

        try
        {
            var db = provider.GetRequiredService<IdentityDbContext>();
            await db.Database.EnsureCreatedAsync();

            if (await db.Users.AnyAsync())
                return;

            var hasher = provider.GetRequiredService<PasswordHasher>();

            var (adminHash, adminSalt) = hasher.Hash("Admin!23");
            var (staffHash, staffSalt) = hasher.Hash("Staff!23");
            var (customerHash, customerSalt) = hasher.Hash("Customer!23");

            db.Users.AddRange(
                new User("admin@arngren.no", "Ingvar Arngren", adminHash, adminSalt, ArngrenRoles.Admin),
                new User("warehouse@arngren.no", "Warehouse Operator", staffHash, staffSalt, ArngrenRoles.Staff),
                new User("customer@example.com", "Demo Customer", customerHash, customerSalt, ArngrenRoles.Customer));

            await db.SaveChangesAsync();
            logger.LogInformation("Identity database seeded with 3 demo accounts.");
        }
        catch (Exception ex)
        {
            StartupDiagnostics.ReportDatabaseFailure(logger, "Identity", ex);
        }
    }
}
