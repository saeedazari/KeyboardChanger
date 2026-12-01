# Acceptance test for artifacts\installer\KeyboardChanger-Setup-*.exe:
# installs per-user and silently, checks the files and shortcut, starts the installed program from
# the Start Menu target, uninstalls silently and checks that nothing is left behind.
#
# It does not and cannot type into other applications, so it cannot prove a correction works; see
# docs/manual-test-log.md.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools/verify-installer.ps1

[CmdletBinding()]
param(
    [string] $SetupPath
)

$ErrorActionPreference = 'Stop'

function Invoke-Silently {
    param([string] $FilePath, [string[]] $Arguments)

    $process = Start-Process -FilePath $FilePath -ArgumentList $Arguments -Wait -PassThru
    Write-Output "RAN=$(Split-Path -Leaf $FilePath) EXIT_CODE=$($process.ExitCode)"
    return $process.ExitCode
}

if ([string]::IsNullOrEmpty($SetupPath)) {
    $scriptDirectory = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
    $SetupPath = (Get-ChildItem (Join-Path $scriptDirectory '..\artifacts\installer\KeyboardChanger-Setup-*.exe') |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 1).FullName
}

$setup = (Resolve-Path $SetupPath).Path
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\KeyboardChanger'
$exe = Join-Path $installDir 'KeyboardChanger.exe'
$uninstaller = Join-Path $installDir 'unins000.exe'
$shortcut = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\KeyboardChanger\KeyboardChanger.lnk'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

Write-Output "SETUP=$setup"
Write-Output "SETUP_SIZE_MB=$([Math]::Round((Get-Item $setup).Length / 1MB, 1))"

# --- install -----------------------------------------------------------------------------------
$installExit = Invoke-Silently $setup @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', '/CURRENTUSER')
Write-Output "INSTALL_OK=$($installExit -eq 0)"
Write-Output "INSTALLED_EXE=$([System.IO.File]::Exists($exe))"
Write-Output "START_MENU_SHORTCUT=$([System.IO.File]::Exists($shortcut))"
Write-Output "UNINSTALLER=$([System.IO.File]::Exists($uninstaller))"

if ([System.IO.File]::Exists($exe)) {
    $info = (Get-Item $exe).VersionInfo
    Write-Output "PRODUCT=$($info.ProductName)"
    Write-Output "PRODUCT_VERSION=$($info.ProductVersion)"
    Write-Output "FILE_VERSION=$($info.FileVersion)"
    Write-Output "COMPANY=$($info.CompanyName)"

    # The installed program must start, stay alive and answer; it is the same build the smoke test used.
    $app = Start-Process -FilePath $exe -PassThru
    Start-Sleep -Seconds 8
    $app.Refresh()
    Write-Output "APP_ALIVE=$(-not $app.HasExited)"
    Write-Output "APP_RESPONDING=$($app.Responding)"
    Write-Output "APP_WORKING_SET_MB=$([Math]::Round($app.WorkingSet64 / 1MB, 1))"

    if (-not $app.HasExited) {
        Stop-Process -Id $app.Id -Force
    }

    Start-Sleep -Seconds 1
    Write-Output "APP_STOPPED=$(-not (Get-Process -Name 'KeyboardChanger' -ErrorAction SilentlyContinue))"

    # An autostart entry is written only when the user turns the setting on; the installer must not
    # add one (the documented decision), so the check is that nothing appears by itself.
    $autoStart = (Get-ItemProperty -Path $runKey -Name 'KeyboardChanger' -ErrorAction SilentlyContinue)
    Write-Output "AUTOSTART_AFTER_INSTALL=$([bool]$autoStart)"

    # Simulate the setting being on, so the uninstaller's cleanup can be checked.
    Set-ItemProperty -Path $runKey -Name 'KeyboardChanger' -Value ('"' + $exe + '"')
    Write-Output "AUTOSTART_SEEDED=True"

    # --- uninstall -----------------------------------------------------------------------------
    $uninstallExit = Invoke-Silently $uninstaller @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-')
    Write-Output "UNINSTALL_OK=$($uninstallExit -eq 0)"
    Write-Output "INSTALL_DIR_REMOVED=$(-not (Test-Path $installDir))"
    Write-Output "SHORTCUT_REMOVED=$(-not (Test-Path $shortcut))"

    $autoStart = (Get-ItemProperty -Path $runKey -Name 'KeyboardChanger' -ErrorAction SilentlyContinue)
    Write-Output "AUTOSTART_REMOVED=$(-not [bool]$autoStart)"
}
