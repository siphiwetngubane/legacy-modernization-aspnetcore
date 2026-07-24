using Microsoft.Extensions.Logging;

namespace Arngren.BuildingBlocks.Common.Extensions;

/// <summary>
/// A service whose database is unreachable will start, but nothing it does will
/// work. That deserves an unmissable message at start-up rather than a quiet log
/// line that only turns into a confusing 500 on the first request.
/// </summary>
public static class StartupDiagnostics
{
    public static void ReportDatabaseFailure(ILogger logger, string serviceName, Exception ex)
    {
        logger.LogError(
            ex,
            """

            ==========================================================================
             {Service}: DATABASE INITIALISATION FAILED
            --------------------------------------------------------------------------
             {Message}

             The service is running, but every request that touches data will return
             503 until this is resolved. Common causes:

               1. SQL Server LocalDB is not running.
                    sqllocaldb info
                    sqllocaldb start MSSQLLocalDB

               2. LocalDB is not installed. Install the "Data storage and processing"
                  workload in the Visual Studio Installer, or change the connection
                  string in appsettings.json to another SQL Server instance
                  (for example Server=.\SQLEXPRESS).

               3. The entity model is invalid. The message above says which property.
            ==========================================================================
            """,
            serviceName,
            ex.Message);
    }
}
