# Starts GameControllerForZwift.exe, waits until the app log shows that SDL2 initialized and enumerated
# devices, checks that the process is still alive, then stops it and prints the log.
# Used by the "ARM smoke test" CI job to prove the x64 build runs under Windows 11 x64 emulation.
# Exit code 0 on success, 1 on failure (with ::error annotations).
param(
    [Parameter(Mandatory)] [string] $ExePath,
    [int] $TimeoutSeconds = 60,
    # Seconds the app must stay alive after the log lines appeared.
    [int] $StableSeconds = 5,
    [string] $Label = ''
)
$ErrorActionPreference = 'Stop'
if (-not $Label) { $Label = Split-Path (Split-Path $ExePath -Parent) -Leaf }

# Lines the app writes on startup (SDL2InputService). Both the init line and one enumeration line are required.
$initPattern = 'SDL2 initialized successfully\.'
$enumPatterns = @('No game controllers found\.', 'SDL2 reports \d+ joystick device\(s\)\.')

function Get-PeMachine([string] $Path) {
    $fs = [System.IO.File]::OpenRead($Path)
    try {
        $br = [System.IO.BinaryReader]::new($fs)
        $fs.Position = 0x3C
        $peOffset = $br.ReadInt32()
        $fs.Position = $peOffset + 4
        $machine = $br.ReadUInt16()
    } finally { $fs.Dispose() }
    switch ($machine) {
        0x8664 { 'x64 (AMD64)' }
        0xAA64 { 'ARM64' }
        0x014C { 'x86' }
        default { '0x{0:X4}' -f $machine }
    }
}

# The size of a file through an open handle. The size in the folder listing lags while the app has the file open.
function Get-LogSize([string] $Path) {
    $fs = [System.IO.File]::Open($Path, 'Open', 'Read', 'ReadWrite')
    try { $fs.Length } finally { $fs.Dispose() }
}

# The size of each log file now, by path. The app writes one file per day, so a later run appends to the earlier file, and
# Windows can report a stale last-write time for a file that is still open. The size tells what this run wrote.
function Get-LogSizes([string[]] $Dirs) {
    $sizes = @{}
    foreach ($d in $Dirs) {
        if (-not (Test-Path $d)) { continue }
        foreach ($f in Get-ChildItem -Path $d -Filter 'gcfz-*.log' -File -ErrorAction SilentlyContinue) { $sizes[$f.FullName] = Get-LogSize $f.FullName }
    }
    return $sizes
}

function Find-NewestLog([string[]] $Dirs, [hashtable] $Before) {
    foreach ($d in $Dirs) {
        if (-not (Test-Path $d)) { continue }
        $f = Get-ChildItem -Path $d -Filter 'gcfz-*.log' -File -ErrorAction SilentlyContinue |
            Where-Object { (Get-LogSize $_.FullName) -gt $(if ($Before.ContainsKey($_.FullName)) { $Before[$_.FullName] } else { 0 }) } |
            Sort-Object Name -Descending | Select-Object -First 1
        if ($f) { return $f }
    }
    return $null
}

function Read-LogText([string] $Path, [long] $Offset = 0) {
    # The app keeps the file open with FileShare.ReadWrite, so open it the same way.
    $fs = [System.IO.File]::Open($Path, 'Open', 'Read', 'ReadWrite')
    try {
        [void]$fs.Seek($Offset, 'Begin')
        [System.IO.StreamReader]::new($fs).ReadToEnd()
    } finally { $fs.Dispose() }
}

$ExePath = (Resolve-Path $ExePath).Path
$exeDir = Split-Path $ExePath -Parent
Write-Host "::group::Smoke test: $Label"
Write-Host "OS architecture (PROCESSOR_ARCHITECTURE): $env:PROCESSOR_ARCHITECTURE"
Write-Host "OS architecture (RuntimeInformation):      $([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture)"
Write-Host "Executable:                                $ExePath"
Write-Host "Executable PE machine type:                $(Get-PeMachine $ExePath)"
Write-Host "DOTNET_ROOT_X64 / DOTNET_ROOT:             '$env:DOTNET_ROOT_X64' / '$env:DOTNET_ROOT'"

# Logs go to %LOCALAPPDATA%\GameControllerForZwift\logs (AppDataPaths.LogsFolder). Only a log written after the start
# counts, so logs of earlier runs in the same folder do not.
$logDirs = @(
    (Join-Path $env:LOCALAPPDATA 'GameControllerForZwift\logs')
)
$started = Get-Date
$before = Get-LogSizes $logDirs
$proc = Start-Process -FilePath $ExePath -WorkingDirectory $exeDir -PassThru
Write-Host "Started PID $($proc.Id)"

$failure = $null
$log = $null
$text = ''
try {
    $deadline = $started.AddSeconds($TimeoutSeconds)
    $ok = $false
    while ((Get-Date) -lt $deadline) {
        if ($proc.HasExited) {
            $failure = "The app exited early with exit code $($proc.ExitCode)."
            break
        }
        if (-not $log) {
            $log = Find-NewestLog -Dirs $logDirs -Before $before
        }
        if ($log) {
            $text = Read-LogText $log.FullName $(if ($before.ContainsKey($log.FullName)) { $before[$log.FullName] } else { 0 })
            if ($text -match $initPattern -and ($enumPatterns | Where-Object { $text -match $_ })) { $ok = $true; break }
        }
        Start-Sleep -Milliseconds 500
    }

    if (-not $failure) {
        if ($ok) {
            Start-Sleep -Seconds $StableSeconds
            $proc.Refresh()
            if ($proc.HasExited) { $failure = "The app started but exited $StableSeconds s later with exit code $($proc.ExitCode)." }
        } elseif (-not $log) {
            $failure = "No gcfz-*.log appeared in '$($logDirs[0])' within $TimeoutSeconds s."
        } else {
            $failure = "Log '$($log.FullName)' did not show the expected lines within $TimeoutSeconds s (need '$initPattern' and one of: $($enumPatterns -join ' | '))."
        }
    }
} finally {
    if (-not $proc.HasExited) {
        [void]$proc.CloseMainWindow()
        if (-not $proc.WaitForExit(10000)) {
            Write-Host 'CloseMainWindow did not stop the app within 10 s, killing it.'
            $proc.Kill($true)
            [void]$proc.WaitForExit(10000)
        }
    }
}

if ($log) {
    Write-Host "--- $($log.FullName) ---"
    Write-Host (Read-LogText $log.FullName $(if ($before.ContainsKey($log.FullName)) { $before[$log.FullName] } else { 0 }))
    Write-Host '--- end of log ---'
}
Write-Host '::endgroup::'

if ($failure) {
    Write-Host "::error title=ARM smoke test failed ($Label)::$failure"
    exit 1
}
Write-Host "Smoke test '$Label' passed: SDL2 initialized and devices were enumerated; the app stayed alive."
exit 0
