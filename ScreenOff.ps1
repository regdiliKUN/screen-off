<#
    ScreenOff.ps1  -  one-click monitor power off
    ---------------------------------------------------------------
    What it does:
        Sends SC_MONITORPOWER / MONITOR_OFF to every top-level window,
        which is exactly the same call Windows itself makes when the
        screen idle-timeout fires.

    What it does NOT do (by design):
        - no registry writes
        - no powercfg / power-plan changes
        - no service, scheduled task or startup entry
        - nothing is written to disk at runtime
        The P/Invoke stub lives in memory only. Close the process and
        every trace is gone.

    Parameters:
        -Delay <seconds>   wait N seconds before turning the screen off
        -LockScreen        lock the workstation first (same as Win+L)
        -Quiet             suppress console output
#>
[CmdletBinding()]
param(
    [int]$Delay = 0,
    [switch]$LockScreen,
    [switch]$Quiet
)

$ErrorActionPreference = 'Stop'

# --- 1) optional: lock the workstation first (prevents an accidental
#         mouse nudge from waking the screen back up) -----------------
if ($LockScreen) {
    try {
        Start-Process -FilePath (Join-Path $env:SystemRoot 'System32\rundll32.exe') `
                      -ArgumentList 'user32.dll,LockWorkStation' `
                      -WindowStyle Hidden
        Start-Sleep -Milliseconds 800
    }
    catch {
        if (-not $Quiet) { Write-Warning ("Lock failed: " + $_.Exception.Message) }
    }
}

# --- 2) optional countdown so you have time to step away --------------
if ($Delay -gt 0) {
    if (-not $Quiet) { Write-Host "Monitor will turn off in $Delay second(s)..." }
    Start-Sleep -Seconds $Delay
}

# --- 3) in-memory P/Invoke, then broadcast the monitor-off command ----
if (-not ('ScreenOff.NativeMethods' -as [type])) {
    Add-Type -Namespace ScreenOff -Name NativeMethods -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
public static extern System.IntPtr SendMessage(System.IntPtr hWnd, uint Msg, System.IntPtr wParam, System.IntPtr lParam);
'@
}

$HWND_BROADCAST  = [IntPtr]0xFFFF
$WM_SYSCOMMAND   = [uint32]0x0112
$SC_MONITORPOWER = [IntPtr]0xF170
$MONITOR_OFF     = [IntPtr]2

[void][ScreenOff.NativeMethods]::SendMessage($HWND_BROADCAST, $WM_SYSCOMMAND, $SC_MONITORPOWER, $MONITOR_OFF)

if (-not $Quiet) { Write-Host 'Monitor-off command sent. Move the mouse or press a key to wake it.' }
