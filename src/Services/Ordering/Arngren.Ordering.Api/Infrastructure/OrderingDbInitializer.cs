using Arngren.BuildingBlocks.Common.Extensions;

namespace Arngren.Ordering.Api.Infrastructure;

public static class OrderingDbInitializer
{
    public static async Task InitialiseAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<OrderingDbContext>>();

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
            await db.Database.EnsureCreatedAsync();
            logger.LogInformation("Ordering database ready.");
        }
        catch (Exception ex)
        {
            StartupDiagnostics.ReportDatabaseFailure(logger, "Ordering", ex);
        }
    }
}
