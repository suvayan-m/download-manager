# Creates a Start menu shortcut for Local IDM.
# Run from the project folder after a build.
$exe = Join-Path $PSScriptRoot "bin\Debug\net10.0-windows10.0.26100.0\win-x64\LocalIDM.exe"
if (-not (Test-Path $exe)) {
    Write-Host "Build the app first: dotnet build"
    exit 1
}
$shell = New-Object -ComObject WScript.Shell
$start = [Environment]::GetFolderPath("StartMenu")
$lnk = Join-Path $start "Local IDM.lnk"
$sc = $shell.CreateShortcut($lnk)
$sc.TargetPath = $exe
$sc.WorkingDirectory = Split-Path $exe
$sc.Description = "Local IDM - Learning Clone"
$sc.Save()
Write-Host "Shortcut created: $lnk"