#Requires -Version 7
<#
.SYNOPSIS
  Builds the Inno Setup installer for the app from a publish folder.

.DESCRIPTION
  Output: <OutDir>/GameControllerForZwift-<version>-win-x64-setup.exe. It installs for the current user, with no
  administrator prompt (windows/installer/GameControllerForZwift.iss, docs/spec/features/installer.md).
  InputDir is a `dotnet publish` output folder, the same one a release zip is made from: GameControllerForZwift.exe
  and the files next to it, with no subfolders (check-publish.ps1). Symbol files (.pdb) are left out.
  Without -Version, the version is <Version> in windows/Directory.Build.props.
  With -PullRequest and -Sha, the version label is <version>-pr<number>-<short sha> (a preview build).
  On GitHub Actions the step output `name` holds the setup file name without .exe.
  -Install installs Inno Setup for the current user when ISCC.exe is not found (windows/installer/inno.ps1).

.EXAMPLE
  pwsh .github/scripts/installer.ps1 -InputDir artifacts/standalone -Install
.EXAMPLE
  pwsh .github/scripts/installer.ps1 -InputDir artifacts/standalone -OutDir release -Version 0.6.0
.EXAMPLE
  pwsh .github/scripts/installer.ps1 -InputDir artifacts/standalone -OutDir artifacts/installer -PullRequest 2 -Sha 0123456789abcdef
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$InputDir,
    [string]$OutDir,
    [string]$Version,
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..' '..')).Path,
    [int]$PullRequest,
    [string]$Sha,
    [switch]$Install
)
$ErrorActionPreference = 'Stop'

. (Join-Path $RepoRoot 'windows' 'installer' 'inno.ps1')   # Find-Iscc, Install-InnoSetup, and the pinned $InnoVersion

if (-not $OutDir) { $OutDir = Join-Path $RepoRoot 'artifacts' 'installer' }
# ISCC resolves a relative path from the script's folder, not from here, so every path it gets must be absolute.
$InputDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($InputDir)
$OutDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)

$global:LASTEXITCODE = 0
& (Join-Path $PSScriptRoot 'check-publish.ps1') -Path $InputDir
if ($LASTEXITCODE -ne 0) { throw "The publish folder $InputDir is not ready to package." }
if (-not (Test-Path -LiteralPath (Join-Path $InputDir 'LICENSE.md'))) { throw "LICENSE.md is missing from $InputDir." }

if (-not $Version) {
    $props = [xml](Get-Content -Raw -LiteralPath (Join-Path $RepoRoot 'windows' 'Directory.Build.props'))
    $Version = @($props.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })[0]
    if (-not $Version) { throw 'No <Version> in windows/Directory.Build.props.' }
}
# Apps & features shows the version without a build label (INST-025). The label names the file of a preview build.
$appVersion = $Version
if ($PullRequest -gt 0 -and $Sha) { $Version = "$Version-pr$PullRequest-$($Sha.Substring(0, 7))" }
if ($Version -notmatch '^(\d+)\.(\d+)\.(\d+)') { throw "The version '$Version' does not start with major.minor.patch." }
$numericVersion = "$($Matches[1]).$($Matches[2]).$($Matches[3]).0"

$iscc = Find-Iscc
if (-not $iscc -and $Install) { Install-InnoSetup; $iscc = Find-Iscc }
if (-not $iscc) { throw "ISCC.exe (Inno Setup 7) was not found. Install Inno Setup $InnoVersion, or pass -Install." }
Write-Host "Inno Setup compiler: $iscc"

$script = Join-Path $RepoRoot 'windows' 'installer' 'GameControllerForZwift.iss'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# The license page shows RTF, so LICENSE.md is turned into formatted text first (INST-024).
. (Join-Path $RepoRoot 'windows' 'installer' 'license.ps1')
$licenseRtf = Join-Path ([IO.Path]::GetTempPath()) "GameControllerForZwift-license-$PID.rtf"
$rtf = ConvertTo-LicenseRtf -Markdown (Get-Content -Raw -LiteralPath (Join-Path $InputDir 'LICENSE.md'))
foreach ($mark in @('**', '](', "`n#")) {
    if ($rtf.Contains($mark)) { throw "The license RTF still holds the Markdown mark '$mark'." }
}
[IO.File]::WriteAllText($licenseRtf, $rtf, [Text.Encoding]::ASCII)

& $iscc "/DAppVersion=$appVersion" "/DVersionLabel=$Version" "/DNumericVersion=$numericVersion" "/DStageDir=$InputDir" "/DOutputDir=$OutDir" "/DLicenseFile=$licenseRtf" $script
Remove-Item -LiteralPath $licenseRtf -ErrorAction SilentlyContinue
if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE." }

$name = "GameControllerForZwift-$Version-win-x64-setup"
$exe = Join-Path $OutDir "$name.exe"
if (-not (Test-Path -LiteralPath $exe)) { throw "Inno Setup did not produce $exe" }
Write-Host ("{0}  {1:n1} MB" -f $exe, ((Get-Item -LiteralPath $exe).Length / 1MB))
if ($env:GITHUB_OUTPUT) { "name=$name" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8 }
Write-Host "Built the installer for version $Version in $OutDir" -ForegroundColor Green
