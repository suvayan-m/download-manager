# Creates a Start menu shortcut for Aurora Download Manager.
# The app is a packaged (MSIX) app, so the shortcut launches it through
# the shell instead of the raw exe (the raw exe cannot run outside the package).
$aumid = "43743C70-16E5-43D5-B539-BA6B419CC672_1z32rh13vfry6!App"
$shell = New-Object -ComObject WScript.Shell
$start = [Environment]::GetFolderPath("StartMenu")
$lnk = Join-Path $start "Aurora Download Manager.lnk"
$sc = $shell.CreateShortcut($lnk)
$sc.TargetPath = "explorer.exe"
$sc.Arguments = "shell:AppsFolder\$aumid"
$sc.Description = "Aurora Download Manager"
$sc.Save()
Write-Host "Shortcut created: $lnk"