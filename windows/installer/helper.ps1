# Helper for the Game Controller for Zwift installer (GameControllerForZwift.iss). It runs under Windows PowerShell
# 5.1, which every supported Windows version has, so keep this file ASCII and free of PowerShell 7 syntax.
#
#   Stop           Asks every running copy of the app to close its window, waits up to 8 seconds, and ends the copies
#                  still running from InstallDir (INST-016). The installer calls it before it replaces or removes
#                  files. A copy running from somewhere else, such as an unpacked zip, is asked to close but is not
#                  ended: its files are not in the way.
param(
    [Parameter(Mandatory)][ValidateSet('Stop')][string]$Action,
    [string]$InstallDir = ''
)
$ErrorActionPreference = 'Stop'
$name = 'GameControllerForZwift'

function Test-InFolder($Process, [string]$Folder) {
    if (-not $Folder) { return $false }
    try { $path = $Process.Path } catch { return $false }
    if (-not $path) { return $false }
    $prefix = $Folder.TrimEnd('\') + '\'
    return $path.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)
}

function Stop-App([string]$Folder) {
    # The app ends when its window closes, after it has stopped the Zwift connection and saved the ride stats.
    foreach ($p in @(Get-Process -Name $name -ErrorAction SilentlyContinue)) {
        try { [void]$p.CloseMainWindow() } catch { }
    }

    $deadline = (Get-Date).AddSeconds(8)
    while ((Get-Date) -lt $deadline -and @(Get-Process -Name $name -ErrorAction SilentlyContinue).Count -gt 0) {
        Start-Sleep -Milliseconds 200
    }

    # A copy from the install folder that is still running would keep its files locked.
    foreach ($p in @(Get-Process -Name $name -ErrorAction SilentlyContinue)) {
        if (Test-InFolder $p $Folder) {
            try { $p.Kill(); [void]$p.WaitForExit(3000) } catch { }
        }
    }
}

try {
    switch ($Action) {
        'Stop' { Stop-App $InstallDir }
    }
}
catch {
    Write-Output "installer-helper: $Action failed: $($_.Exception.Message)"
}
exit 0
