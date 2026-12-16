#Requires -Version 7
<#
.SYNOPSIS
  Installs, upgrades, and uninstalls the Game Controller for Zwift installer in silent mode, and checks what each step
  leaves behind.

.DESCRIPTION
  The test runs these steps for the current user, against a temporary install folder:
    1. A clean install: files, the uninstall entry, the Start menu entry, and no startup entry or desktop shortcut.
    2. An upgrade with both tasks, while the app runs and saved data and a stale library exist. The running app must
       be closed, the stale library removed, the saved data kept, and the Run value must start the installed app
       minimized (INST-016 to INST-018).
    3. The app started the way the Run value starts it: it opens minimized (INST-040), and a second start ends at once
       and brings the first window back (INST-041).
    4. An uninstall while the app runs: it closes the app, removes the program, the shortcuts, the uninstall entry,
       and the Run value, and keeps the data folder (INST-030 to INST-033).
    5. An install and an uninstall with /PURGEDATA, which removes the data folder.
    6. An install into the default folder, apart from the data folder.
  It writes to the real %LOCALAPPDATA%\GameControllerForZwift and HKCU, so it runs on a CI runner (CI is set) or on a
  test machine with -Force, and only when that data folder does not exist yet.
  "The app started" means its log shows that SDL2 initialized and listed devices, as in smoke-test-app.ps1.

.EXAMPLE
  pwsh windows/tests/installer/installer-smoke.ps1 -InstallerPath artifacts/installer/GameControllerForZwift-0.6.0-win-x64-setup.exe -Force
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$InstallerPath,
    [switch]$Force,
    # Also write every check as JUnit XML for the Installer Test Results report.
    [string]$JUnitPath
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'junit.ps1')

if (-not $Force -and -not $env:CI) {
    throw 'This test installs and removes the app for the current user. Run it on a CI runner or a test machine, or pass -Force.'
}
$installer = (Resolve-Path -LiteralPath $InstallerPath).Path
if ((Split-Path $installer -Leaf) -notmatch '^GameControllerForZwift-(?<version>.+)-win-x64-setup\.exe$') {
    throw "Unexpected installer name: $installer"
}
$version = $Matches['version']
# Apps & features shows the version without the build label of a preview build (INST-025).
$appVersion = $version -replace '-pr\d+-[0-9a-f]+$', ''
$suite = New-JUnitSuite 'installer-win-x64'
$script:Part = 'setup'

$appName = 'Game Controller for Zwift'
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{CF4859E2-471F-4EA2-A473-0824D28560DD}_is1'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runValue = 'GameControllerForZwift'
$dataDir = Join-Path $env:LOCALAPPDATA 'GameControllerForZwift'
$logsDir = Join-Path $dataDir 'logs'
$settingsFile = Join-Path $dataDir 'settings.json'
$mappingFile = Join-Path $dataDir 'Profiles\installer-test.json'
$defaultDir = Join-Path $env:LOCALAPPDATA "Programs\$appName"
$startMenuLink = Join-Path ([Environment]::GetFolderPath('Programs')) "$appName.lnk"
$desktopLink = Join-Path ([Environment]::GetFolderPath('Desktop')) "$appName.lnk"
$root = Join-Path ([IO.Path]::GetTempPath()) ("gcfz-installer-" + [guid]::NewGuid().ToString('N'))
$installDir = Join-Path $root 'app'
$logFile = Join-Path $root 'setup.log'
$appExe = Join-Path $installDir 'GameControllerForZwift.exe'

if (Test-Path -LiteralPath $dataDir) { throw "$dataDir already exists; this test would remove it." }
if (Test-Path -LiteralPath $uninstallKey) { throw 'Game Controller for Zwift is already installed for this user; uninstall it first.' }
if (Test-Path -LiteralPath $defaultDir) { throw "$defaultDir already exists; this test would remove it." }
if (Get-Process -Name 'GameControllerForZwift' -ErrorAction SilentlyContinue) { throw 'Game Controller for Zwift is running; close it first.' }
New-Item -ItemType Directory -Path $root | Out-Null

Add-Type -Namespace Gcfz -Name Win32 -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
'@

# One check, reported as one JUnit case named after the part of the test it belongs to.
function Assert-That([bool]$Condition, [string]$Message) {
    if (-not $Condition) {
        Add-JUnitCase $suite "$($script:Part): $Message" 'failed' "FAILED: $Message"
        throw "FAILED: $Message"
    }
    Add-JUnitCase $suite "$($script:Part): $Message"
    Write-Host "ok: $Message"
}

function Show-Log {
    if (Test-Path -LiteralPath $logFile) { Get-Content -LiteralPath $logFile | Select-Object -Last 60 | ForEach-Object { Write-Host "  setup.log: $_" } }
}

function Invoke-Setup([string[]]$Extra = @(), [switch]$DefaultFolder) {
    $arguments = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$logFile`"") + $Extra
    if (-not $DefaultFolder) { $arguments += "/DIR=`"$installDir`"" }
    $p = Start-Process -FilePath $installer -ArgumentList $arguments -Wait -PassThru
    if ($p.ExitCode -ne 0) { Show-Log; throw "The installer exited with code $($p.ExitCode)." }
}

function Invoke-Uninstall([string[]]$Extra = @(), [string]$Folder = $installDir) {
    $arguments = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$logFile`"") + $Extra
    $p = Start-Process -FilePath (Join-Path $Folder 'unins000.exe') -ArgumentList $arguments -Wait -PassThru
    if ($p.ExitCode -ne 0) { Show-Log; throw "The uninstaller exited with code $($p.ExitCode)." }
    # The first uninstaller process hands over to a copy in the temporary folder; wait for the program to go.
    $deadline = (Get-Date).AddSeconds(30)
    while ((Test-Path -LiteralPath (Join-Path $Folder 'GameControllerForZwift.exe')) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 300 }
}

function Wait-Until([scriptblock]$Condition, [int]$Seconds) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        if (& $Condition) { return $true }
        Start-Sleep -Milliseconds 300
    }
    return $false
}

# The size of a file through an open handle. The size in the folder listing lags while the app has the file open.
function Get-LogSize([string]$Path) {
    $fs = [IO.File]::Open($Path, 'Open', 'Read', 'ReadWrite')
    try { $fs.Length } finally { $fs.Dispose() }
}

# The size of each log file now, by path. The app writes one file per day, so a later run appends to the earlier file.
function Get-LogSizes {
    $sizes = @{}
    if (Test-Path -LiteralPath $logsDir) {
        foreach ($f in Get-ChildItem -LiteralPath $logsDir -Filter 'gcfz-*.log' -File) { $sizes[$f.FullName] = Get-LogSize $f.FullName }
    }
    return $sizes
}

# True when what a log gained since $Before shows that SDL2 initialized and listed devices (the app is up).
function Test-AppLog([hashtable]$Before) {
    if (-not (Test-Path -LiteralPath $logsDir)) { return $false }
    foreach ($f in @(Get-ChildItem -LiteralPath $logsDir -Filter 'gcfz-*.log' -File)) {
        $offset = if ($Before.ContainsKey($f.FullName)) { $Before[$f.FullName] } else { 0 }
        $fs = [IO.File]::Open($f.FullName, 'Open', 'Read', 'ReadWrite')
        try {
            [void]$fs.Seek($offset, 'Begin')
            $text = [IO.StreamReader]::new($fs).ReadToEnd()
        } finally { $fs.Dispose() }
        if ($text -match 'SDL2 initialized successfully\.' -and $text -match '(No game controllers found\.|SDL2 reports \d+ joystick device\(s\)\.)') { return $true }
    }
    return $false
}

# Starts the installed app and waits until its log shows it is up; an app that does not start fails the test.
function Start-App([string[]]$Arguments = @()) {
    $before = Get-LogSizes
    $p = if ($Arguments.Count) { Start-Process -FilePath $appExe -ArgumentList $Arguments -PassThru } else { Start-Process -FilePath $appExe -PassThru }
    $started = Wait-Until { Test-AppLog $before } 60
    if (-not $started -and -not $p.HasExited) { $p.Kill() }
    Assert-That $started 'the installed app starts within 60 seconds'
    return $p
}

# The handle of the app's main window, once it has one.
function Get-WindowHandle([System.Diagnostics.Process]$Process) {
    $deadline = (Get-Date).AddSeconds(15)
    while ((Get-Date) -lt $deadline) {
        $Process.Refresh()
        if ($Process.MainWindowHandle -ne [IntPtr]::Zero) { return $Process.MainWindowHandle }
        Start-Sleep -Milliseconds 300
    }
    return [IntPtr]::Zero
}

try {
    Write-Host "Installer: $installer (version $version)"

    $script:Part = 'clean install'
    Invoke-Setup
    Assert-That (Test-Path -LiteralPath $appExe) 'GameControllerForZwift.exe is installed'
    Assert-That (Test-Path -LiteralPath (Join-Path $installDir 'LICENSE.md')) 'LICENSE.md is installed'
    Assert-That (Test-Path -LiteralPath (Join-Path $installDir 'unins000.exe')) 'the uninstaller is installed'
    Assert-That (-not (Get-ChildItem -LiteralPath $installDir -Filter '*.pdb')) 'no symbol files are installed'
    Assert-That (@(Get-ChildItem -LiteralPath $installDir -Directory).Count -eq 0) 'the install folder has no subfolders'
    $entry = Get-ItemProperty -LiteralPath $uninstallKey
    Assert-That ($entry.DisplayName -eq $appName) "the uninstall entry is named $appName, without the version"
    Assert-That ($entry.DisplayVersion -eq $appVersion) "the uninstall entry shows version $appVersion, without a build label (got: $($entry.DisplayVersion))"
    Assert-That ($entry.Publisher -eq 'Voltage Solutions') 'the uninstall entry shows the publisher'
    Assert-That (Test-Path -LiteralPath $startMenuLink) 'the Start menu entry is added'
    Assert-That (-not (Test-Path -LiteralPath $desktopLink)) 'no desktop shortcut without the desktop task'
    Assert-That (-not (Get-ItemProperty -LiteralPath $runKey -Name $runValue -ErrorAction SilentlyContinue)) 'no startup entry without the startup task'

    $script:Part = 'upgrade'
    # Saved data, a library the new version does not have, and the app running from the install folder.
    New-Item -ItemType Directory -Force -Path (Split-Path $mappingFile) | Out-Null
    $oldSettings = '{"appearance":"Dark","extra":{"list":[1,2]}}'
    [IO.File]::WriteAllText($settingsFile, $oldSettings, [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($mappingFile, '{"name":"installer test"}', [Text.UTF8Encoding]::new($false))
    Set-Content -LiteralPath (Join-Path $installDir 'stale.dll') -Value 'old'
    $app = Start-App
    Invoke-Setup @('/TASKS="startup,desktopicon"')
    Assert-That ($app.WaitForExit(1000)) 'the installer closed the running app'
    Assert-That ([bool](Select-String -LiteralPath $logFile -Pattern 'Version check: installed .+, installing .+, order 0' -Quiet)) 'the installer sees the earlier install as the same release'
    Assert-That (-not (Test-Path -LiteralPath (Join-Path $installDir 'stale.dll'))) 'a library the new version does not have is removed'
    $run = (Get-ItemProperty -LiteralPath $runKey -Name $runValue -ErrorAction SilentlyContinue).$runValue
    Assert-That ($run -eq "`"$appExe`" --minimized") "the startup task writes the Run value that starts the installed app minimized (got: $run)"
    Assert-That (Test-Path -LiteralPath $desktopLink) 'the desktop task adds a desktop shortcut'
    Assert-That ([IO.File]::ReadAllText($settingsFile) -eq $oldSettings) 'the upgrade keeps settings.json'
    Assert-That (Test-Path -LiteralPath $mappingFile) 'the upgrade keeps saved mappings'

    $script:Part = 'start at sign-in'
    $app = Start-App @('--minimized')
    $handle = Get-WindowHandle $app
    Assert-That ($handle -ne [IntPtr]::Zero) 'the app started with --minimized has a main window'
    Assert-That ([Gcfz.Win32]::IsIconic($handle)) 'the app started with --minimized opens minimized'
    $second = Start-Process -FilePath $appExe -PassThru
    Assert-That ($second.WaitForExit(15000)) 'a second start ends while the first copy runs'
    $app.Refresh()
    Assert-That (-not $app.HasExited) 'the first copy keeps running'
    Assert-That (Wait-Until { -not [Gcfz.Win32]::IsIconic($handle) } 10) 'a second start brings the first window back'

    $script:Part = 'uninstall'
    Invoke-Uninstall
    Assert-That ($app.WaitForExit(1000)) 'the uninstaller closed the running app'
    Assert-That (-not (Test-Path -LiteralPath $appExe)) 'the program files are removed'
    Assert-That (-not (Test-Path -LiteralPath $uninstallKey)) 'the uninstall entry is removed'
    Assert-That (-not (Test-Path -LiteralPath $startMenuLink)) 'the Start menu entry is removed'
    Assert-That (-not (Test-Path -LiteralPath $desktopLink)) 'the desktop shortcut is removed'
    Assert-That (-not (Get-ItemProperty -LiteralPath $runKey -Name $runValue -ErrorAction SilentlyContinue)) 'the startup entry is removed'
    Assert-That ((Test-Path -LiteralPath $settingsFile) -and (Test-Path -LiteralPath $mappingFile)) 'a silent uninstall keeps settings and saved mappings'

    $script:Part = 'uninstall with /PURGEDATA'
    Invoke-Setup
    Invoke-Uninstall @('/PURGEDATA')
    Assert-That (-not (Test-Path -LiteralPath $dataDir)) '/PURGEDATA removes the data folder'

    $script:Part = 'default folder'
    # The default folder is %LOCALAPPDATA%\Programs\Game Controller for Zwift, apart from the data folder.
    New-Item -ItemType Directory -Force -Path $logsDir | Out-Null
    [IO.File]::WriteAllText($settingsFile, '{}', [Text.UTF8Encoding]::new($false))
    Invoke-Setup -DefaultFolder
    Assert-That (Test-Path -LiteralPath (Join-Path $defaultDir 'GameControllerForZwift.exe')) "the default folder is %LOCALAPPDATA%\Programs\$appName"
    Assert-That (-not (Test-Path -LiteralPath (Join-Path $dataDir 'GameControllerForZwift.exe'))) 'nothing is installed in the data folder'
    Invoke-Uninstall -Folder $defaultDir
    Assert-That (-not (Test-Path -LiteralPath (Join-Path $defaultDir 'GameControllerForZwift.exe'))) 'the program is removed from the default folder'
    Assert-That ((Test-Path -LiteralPath $settingsFile) -and (Test-Path -LiteralPath $logsDir)) 'settings and logs stay'

    Write-Host 'Installer test passed.' -ForegroundColor Green
}
catch {
    Show-Log
    $last = if ($suite.Cases.Count) { $suite.Cases[$suite.Cases.Count - 1] } else { $null }
    if (-not $last -or $last.Outcome -ne 'failed') { Add-JUnitCase $suite "$($script:Part): runs to the end" 'failed' $_.Exception.Message }
    throw
}
finally {
    Save-JUnit $suite $JUnitPath
    foreach ($p in @(Get-Process -Name 'GameControllerForZwift' -ErrorAction SilentlyContinue)) {
        if ($p.Path -and ($p.Path.StartsWith($root, [StringComparison]::OrdinalIgnoreCase) -or $p.Path.StartsWith($defaultDir, [StringComparison]::OrdinalIgnoreCase))) { $p.Kill() }
    }
    if (Test-Path -LiteralPath $uninstallKey) {
        $unins = Join-Path (Get-ItemProperty -LiteralPath $uninstallKey).InstallLocation 'unins000.exe'
        if (Test-Path -LiteralPath $unins) { Start-Process -FilePath $unins -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/PURGEDATA' -Wait }
    }
    Remove-ItemProperty -LiteralPath $runKey -Name $runValue -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $startMenuLink, $desktopLink -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $dataDir -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $defaultDir -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}
