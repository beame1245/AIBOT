param(
  [Parameter(Mandatory = $true)]
  [string]$ExtensionId,
  [string]$Model = "qwen3.5:4b"
)

$ErrorActionPreference = "Stop"

if ($ExtensionId -notmatch '^[a-p]{32}$') {
  throw "ExtensionId must be the 32-character ID shown on chrome://extensions."
}

$ollama = Get-Command ollama -ErrorAction SilentlyContinue
if (-not $ollama) {
  Write-Host "Ollama is not installed. Install it from https://ollama.com/download/windows, then rerun this script." -ForegroundColor Yellow
  exit 1
}

$origin = "chrome-extension://$ExtensionId"
$current = [Environment]::GetEnvironmentVariable("OLLAMA_ORIGINS", "User")
$origins = @()
if ($current) {
  $origins += $current.Split(",") | ForEach-Object { $_.Trim() }
}
if ($origins -notcontains $origin) {
  $origins += $origin
}
$newValue = ($origins | Where-Object { $_ } | Select-Object -Unique) -join ","

[Environment]::SetEnvironmentVariable("OLLAMA_ORIGINS", $newValue, "User")
$env:OLLAMA_ORIGINS = $newValue

Write-Host "Allowed this browser extension to call your local Ollama server:" -ForegroundColor Green
Write-Host "  $origin"
Write-Host ""
Write-Host "Downloading model $Model. qwen3.5:4b is about 3.3–4.0 GB." -ForegroundColor Cyan
& $ollama.Source pull $Model
if ($LASTEXITCODE -ne 0) {
  throw "Ollama could not download the model. Check the model name, disk space, and network connection."
}

Write-Host ""
Write-Host "Setup saved. Ollama must be restarted to read OLLAMA_ORIGINS." -ForegroundColor Yellow
Write-Host "1. Exit Ollama from its notification-area menu."
Write-Host "2. Start Ollama again from the Windows Start menu."
Write-Host "3. Return to the extension, open Settings, and press Check local AI."
Write-Host "4. Select Local AI and save."
