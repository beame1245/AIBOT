$ErrorActionPreference = 'Stop'
Write-Host 'Deep Desktop AI environment check' -ForegroundColor Cyan
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) { Write-Error '.NET SDK not found. Install the .NET 10 SDK first.' }
dotnet --list-sdks
if (-not (dotnet --list-sdks | Select-String '^10\.')) { Write-Error '.NET 10 SDK is required.' }
Write-Host 'Environment looks ready.' -ForegroundColor Green
