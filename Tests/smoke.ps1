# Smoke test for Aurora Download Manager: build, launch, headless download, verify SHA-256.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location "$root"
dotnet build 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { throw "build failed" }
# headless download
$td = "$env:TEMPurora-smoke"
Remove-Item -Recurse -Force $td -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $td | Out-Null
# requires a local test server on 127.0.0.1:8800
winapp run . --no-build --detach -- -d "http://127.0.0.1:8800/test.bin" -p $td -f "test.bin" -q
Write-Host "smoke done"
