$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
Set-Location $ProjectRoot

dotnet restore .\DeepDesktopAI.csproj
dotnet publish .\DeepDesktopAI.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true --output .\artifacts\publish

Write-Host "Published: $ProjectRoot\artifacts\publish\DeepDesktopAI.exe" -ForegroundColor Green

$iscc = Get-Command ISCC.exe -ErrorAction SilentlyContinue
if ($iscc) {
  & $iscc.Source .\scripts\installer.iss
  Write-Host "Installer: $ProjectRoot\artifacts\installer\DeepDesktopAI-Setup-win-x64.exe" -ForegroundColor Green
} else {
  Write-Host 'Inno Setup not found; standalone executable was published. Install Inno Setup to also generate a setup installer.' -ForegroundColor Yellow
}
