param(
  [string]$ExtensionId = ""
)
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$hostDir = Join-Path $env:LOCALAPPDATA "AuroraDM\NativeHost"
New-Item -ItemType Directory -Force $hostDir | Out-Null
# Build the host
Set-Location $here
dotnet build -c Release 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { throw "build failed" }
$exe = Join-Path $here "bin\Release\net10.0\NativeHost.exe"
if (!(Test-Path $exe)) { $exe = Join-Path $here "bin\Release\net10.0\NativeHost" }
Copy-Item $exe (Join-Path $hostDir "NativeHost.exe") -Force

# Manifest
$manifestPath = Join-Path $hostDir "com.auroradm.host.json"
$manifest = @{
  name = "com.auroradm.host"
  description = "Aurora Download Manager native messaging host"
  path = (Join-Path $hostDir "NativeHost.exe")
  type = "stdio"
  allowed_origins = @()
}
if ($ExtensionId) {
  $manifest.allowed_origins = @("chrome-extension://$ExtensionId/")
}
$manifest | ConvertTo-Json -Depth 4 | Set-Content -Path $manifestPath -Encoding UTF8

# Registry (HKCU, user-level, safe)
$chromeKey = "HKCU:\Software\Google\Chrome\NativeMessagingHosts\com.auroradm.host"
$edgeKey = "HKCU:\Software\Microsoft\Edge\NativeMessagingHosts\com.auroradm.host"
New-Item -Path $chromeKey -Force | Out-Null
Set-ItemProperty -Path $chromeKey -Name "(Default)" -Value $manifestPath
New-Item -Path $edgeKey -Force | Out-Null
Set-ItemProperty -Path $edgeKey -Name "(Default)" -Value $manifestPath

Write-Host "Installed native host to $hostDir"
Write-Host "Manifest: $manifestPath"
if (-not $ExtensionId) {
  Write-Host "NOTE: allowed_origins is empty. Load the extension in the browser, get its ID from chrome://extensions, then re-run: Install.ps1 -ExtensionId <id>"
}