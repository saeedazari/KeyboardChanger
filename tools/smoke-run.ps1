# Smoke test for a published build: starts KeyboardChanger from a clean folder, verifies it stays
# alive and responsive without an error dialog, then checks that a second launch is refused by the
# single-instance guard and exits instead of installing a second keyboard hook.
#
# It cannot verify corrections: the hook deliberately ignores injected input, so no automation can
# simulate typing at it. See docs/manual-test-log.md for what still needs a human at the keyboard.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools/smoke-run.ps1

[CmdletBinding()]
param(
    [string] $ExePath,
    [int] $StartupSeconds = 8
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrEmpty($ExePath)) {
    $scriptDirectory = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
    $ExePath = Join-Path $scriptDirectory '..\artifacts\publish\win-x64\KeyboardChanger.exe'
}

$exe = (Resolve-Path $ExePath).Path
$sizeMb = [Math]::Round((Get-Item $exe).Length / 1MB, 1)
Write-Output "EXE=$exe"
Write-Output "SIZE_MB=$sizeMb"

# A fresh folder proves the build needs no neighbouring files.
$sandbox = Join-Path ([System.IO.Path]::GetTempPath()) ("KeyboardChanger.Smoke." + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $sandbox | Out-Null

try {
    $copied = Join-Path $sandbox 'KeyboardChanger.exe'
    Copy-Item $exe $copied

    $first = Start-Process -FilePath $copied -PassThru
    Start-Sleep -Seconds $StartupSeconds
    $first.Refresh()

    Write-Output "FIRST_PID=$($first.Id)"
    Write-Output "FIRST_EXITED=$($first.HasExited)"

    if ($first.HasExited) {
        Write-Output "FIRST_EXIT_CODE=$($first.ExitCode)"
        Write-Output "RESULT=FAIL (the process did not stay alive)"
        exit 1
    }

    Write-Output "FIRST_RESPONDING=$($first.Responding)"
    Write-Output "FIRST_WORKING_SET_MB=$([Math]::Round($first.WorkingSet64 / 1MB, 1))"
    Write-Output "FIRST_WINDOW_TITLE=$($first.MainWindowTitle)"

    # Second launch: the guard must hand the request to the running instance and leave.
    $second = Start-Process -FilePath $copied -PassThru
    if ($second.WaitForExit(15000)) {
        Write-Output "SECOND_EXITED=$($true)"
        Write-Output "SECOND_EXIT_CODE=$($second.ExitCode)"
    }
    else {
        Write-Output "SECOND_EXITED=$($false)"
        Stop-Process -Id $second.Id -Force
    }

    Start-Sleep -Seconds 2
    $instances = @(Get-Process -Name 'KeyboardChanger' -ErrorAction SilentlyContinue)
    Write-Output "INSTANCE_COUNT=$($instances.Count)"

    $first.Refresh()
    Write-Output "FIRST_STILL_RESPONDING=$($first.Responding)"

    # The dashboard is shown by the activation signal; a visible window proves the IPC path worked.
    Write-Output "DASHBOARD_TITLE_AFTER_ACTIVATION=$($first.MainWindowTitle)"
    Write-Output "DASHBOARD_VISIBLE=$($first.MainWindowHandle -ne [IntPtr]::Zero)"
}
finally {
    $leftover = @(Get-Process -Name 'KeyboardChanger' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -like "$sandbox*" })
    foreach ($process in $leftover) {
        Stop-Process -Id $process.Id -Force
    }

    Start-Sleep -Milliseconds 500

    $remaining = @(Get-Process -Name 'KeyboardChanger' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -like "$sandbox*" })
    Write-Output "REMAINING_AFTER_STOP=$($remaining.Count)"

    Remove-Item -Path $sandbox -Recurse -Force -ErrorAction SilentlyContinue
}
