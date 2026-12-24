param(
  [Parameter(Mandatory = $true)]
  [string]$ExtensionId,
  [string]$Model = "qwen3.5:4b"
)

$ErrorActionPreference = "Stop"

if ($ExtensionId -notmatch "^[a-p]{32}$") {
  throw "ExtensionId must contain exactly 32 characters (a-p), copied from chrome://extensions."
}

$ollamaCommand = Get-Command "ollama" -ErrorAction SilentlyContinue
if (-not $ollamaCommand) {
  Write-Host "Ollama is not installed. Install it from https://ollama.com/download/windows, then run this script again." -ForegroundColor Yellow
  exit 1
}

$origin = "chrome-extension://$ExtensionId"
$existing = [Environment]::GetEnvironmentVariable("OLLAMA_ORIGINS", "User")
$origins = @()
if (-not [string]::IsNullOrWhiteSpace($existing)) {
  $origins += $existing.Split(",") | ForEach-Object { $_.Trim() }
}
if ($origins -notcontains $origin) {
  $origins += $origin
}
$newOrigins = ($origins | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Unique) -join ","

[Environment]::SetEnvironmentVariable("OLLAMA_ORIGINS", $newOrigins, "User")
$env:OLLAMA_ORIGINS = $newOrigins

Write-Host ""
Write-Host "Allowed this extension to access the local Ollama server:" -ForegroundColor Green
Write-Host $origin
Write-Host ""
Write-Host "Downloading model: $Model" -ForegroundColor Cyan
& $ollamaCommand.Source pull $Model
if ($LASTEXITCODE -ne 0) {
  throw "Ollama failed to download the model. Check your internet connection and available disk space."
}

Write-Host ""
Write-Host "Setup completed." -ForegroundColor Green
Write-Host "Next steps:"
Write-Host "1. Exit Ollama from its notification-area menu."
Write-Host "2. Start Ollama again from the Windows Start menu."
Write-Host "3. Reload Deep Desktop AI at chrome://extensions."
Write-Host "4. Refresh the webpage, press F9, open Settings, and choose Local AI."
Write-Host "5. Click Check local AI, then Save."
