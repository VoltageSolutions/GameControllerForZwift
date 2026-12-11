# Finds or installs Inno Setup 7, the compiler behind windows/installer/GameControllerForZwift.iss.
# Dot-sourced by .github/scripts/installer.ps1.

# The Inno Setup release that builds the installers. Raise it on purpose, then check a build and the installer test.
$InnoVersion = '7.1.1'
# The installers are signed with this publisher name (https://jrsoftware.org/isdl.php).
$InnoPublisher = 'Pyrsys B.V.'

function Find-Iscc {
    # An Inno Setup install records its folder in its uninstall entry, for the user or for all users.
    foreach ($hive in 'HKCU', 'HKLM') {
        $entry = Get-ItemProperty -Path "${hive}:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 7_is1" -ErrorAction SilentlyContinue
        if ($entry -and $entry.InstallLocation) {
            $candidate = Join-Path $entry.InstallLocation 'ISCC.exe'
            if (Test-Path -LiteralPath $candidate) { return $candidate }
        }
    }
    foreach ($root in (Join-Path $env:LOCALAPPDATA 'Programs'), $env:ProgramFiles, ${env:ProgramFiles(x86)}) {
        if (-not $root) { continue }
        $candidate = Join-Path $root 'Inno Setup 7' 'ISCC.exe'
        if (Test-Path -LiteralPath $candidate) { return $candidate }
    }
}

function Install-InnoSetup {
    $name = "innosetup-$InnoVersion-x64.exe"
    $setup = Join-Path ([IO.Path]::GetTempPath()) $name
    Write-Host "Installing Inno Setup $InnoVersion for the current user"
    Invoke-WebRequest -Uri "https://github.com/jrsoftware/issrc/releases/download/is-$($InnoVersion -replace '\.', '_')/$name" -OutFile $setup
    $signature = Get-AuthenticodeSignature -LiteralPath $setup
    if ($signature.Status -ne 'Valid') { throw "The Inno Setup download is not validly signed: $($signature.Status)." }
    if ($signature.SignerCertificate.Subject -notmatch [regex]::Escape($InnoPublisher)) {
        throw "The Inno Setup download is signed by $($signature.SignerCertificate.Subject), not $InnoPublisher."
    }
    $p = Start-Process -FilePath $setup -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', '/CURRENTUSER' -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "The Inno Setup installer failed with exit code $($p.ExitCode)." }
    Remove-Item -LiteralPath $setup -Force
}
