<#
    Starts every service in its own PowerShell window.
    Useful outside Visual Studio; inside VS use the "All services" launch profile
    or right-click the solution > Configure Startup Projects > Multiple.
#>

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

$projects = @(
    "src\Services\Identity\Arngren.Identity.Api",
    "src\Services\Catalog\Arngren.Catalog.Api",
    "src\Services\Inventory\Arngren.Inventory.Api",
    "src\Services\Ordering\Arngren.Ordering.Api",
    "src\Gateway\Arngren.Gateway"
)

Write-Host "Building the solution..." -ForegroundColor Cyan
dotnet build "$root\Arngren.sln" --nologo

foreach ($project in $projects) {
    $full = Join-Path $root $project
    Write-Host "Starting $project" -ForegroundColor Green
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$full'; dotnet run"
    Start-Sleep -Seconds 2
}

Write-Host ""
Write-Host "Gateway:   http://localhost:5000" -ForegroundColor Yellow
Write-Host "Identity:  http://localhost:5001/swagger"
Write-Host "Catalog:   http://localhost:5002/swagger"
Write-Host "Inventory: http://localhost:5003/swagger"
Write-Host "Ordering:  http://localhost:5004/swagger"
