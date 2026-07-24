<#
.SYNOPSIS
    Points all four Arngren services at a SQL Server instance.

.DESCRIPTION
    Each service owns its own database, so the connection string lives in four
    separate appsettings.json files. This rewrites all of them consistently.

.EXAMPLE
    .\set-database.ps1                              # local SQL Express (default)
    .\set-database.ps1 -Server "SIPHIWE-NGUBANE\SQLEXPRESS"
    .\set-database.ps1 -LocalDb                     # back to LocalDB
    .\set-database.ps1 -Server "db01" -UserId sa -Password "..."
#>

[CmdletBinding()]
param(
    [string]$Server = ".\SQLEXPRESS",
    [switch]$LocalDb,
    [string]$UserId,
    [string]$Password
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

if ($LocalDb) { $Server = "(localdb)\MSSQLLocalDB" }

$services = @(
    @{ Path = "src\Services\Identity\Arngren.Identity.Api\appsettings.json";   Key = "IdentityDb";  Database = "Arngren.Identity" },
    @{ Path = "src\Services\Catalog\Arngren.Catalog.Api\appsettings.json";     Key = "CatalogDb";   Database = "Arngren.Catalog" },
    @{ Path = "src\Services\Inventory\Arngren.Inventory.Api\appsettings.json"; Key = "InventoryDb"; Database = "Arngren.Inventory" },
    @{ Path = "src\Services\Ordering\Arngren.Ordering.Api\appsettings.json";   Key = "OrderingDb";  Database = "Arngren.Ordering" }
)

# Encrypt=True is the client default from SqlClient 4.0 onwards; a local instance
# uses a self-signed certificate, so TrustServerCertificate has to accompany it.
$auth = if ($UserId) { "User ID=$UserId;Password=$Password" } else { "Integrated Security=True" }

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$serverEscaped = $Server.Replace('\', '\\')

foreach ($service in $services) {
    $file = Join-Path $root $service.Path
    if (-not (Test-Path $file)) {
        Write-Warning "Skipping missing file: $($service.Path)"
        continue
    }

    $connection = "Server=$serverEscaped;Database=$($service.Database);$auth;" +
                  "Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True;" +
                  "Application Name=$($service.Database)"

    $content = [System.IO.File]::ReadAllText($file)
    $pattern = '("' + $service.Key + '":\s*")[^"]*(")'
    $updated = [System.Text.RegularExpressions.Regex]::Replace(
        $content, $pattern, { param($m) $m.Groups[1].Value + $connection + $m.Groups[2].Value })

    if ($updated -eq $content) {
        Write-Warning "No connection string named '$($service.Key)' found in $($service.Path)"
        continue
    }

    [System.IO.File]::WriteAllText($file, $updated, $utf8NoBom)
    Write-Host "  $($service.Key.PadRight(12)) -> $Server / $($service.Database)" -ForegroundColor Green
}

Write-Host ""
Write-Host "All four services now point at $Server." -ForegroundColor Cyan
Write-Host "Databases are created and seeded automatically on the next run." -ForegroundColor Gray
Write-Host ""
Write-Host "Verify the instance is reachable with:" -ForegroundColor Gray
Write-Host "  sqlcmd -S `"$Server`" -Q `"SELECT @@VERSION`"" -ForegroundColor Gray
