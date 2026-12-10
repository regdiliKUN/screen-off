[简体中文](README.md) | **English** | [日本語](README.ja.md)

# ScreenOff · One-Click Screen Off 2.0

Double-click `ScreenOff.exe`; after input has been still for about 0.8 s, it turns the monitor off. Move the mouse or press a key to wake it.

![Icon](ScreenOff-preview.png)

## Usage

Download `ScreenOff-v2.0.0-portable.zip` from this repository's Releases and unzip it into a fixed folder (e.g. `I:\Tools\ScreenOff`). Double-click the EXE to run; the EXE has its icon built in, so copying it on its own also works.

For a desktop shortcut, run in PowerShell:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install-Shortcut.ps1
```

The install script keeps the desktop shortcut name "一键息屏.lnk" (One-click screen off) and points its target directly at the EXE in the current folder; an existing shortcut is first backed up to `%LOCALAPPDATA%\ScreenOff\Backups`. Run the install script again after moving the app.

Supports Windows 10 / 11 and needs the built-in .NET Framework 4.x. The program is an AnyCPU single-file Windows app and needs no Python, PowerShell launch chain or administrator rights; PowerShell is only used for creating the shortcut, building and packaging.

## Stability improvements

- Calls the Windows API directly from the EXE, removing the VBS → PowerShell → dynamic compilation launch chain from everyday use.
- Waits for the launching click to end and input to settle; with continuous input or a held activation key it waits at most 10 s, then cancels this screen-off.
- Merges overlapping launches with a session-wide named mutex, reducing multiple requests from repeated clicks.
- Sends `SC_MONITORPOWER` to the Shell window, with a 1500 ms timeout on each `SendMessageTimeout`, avoiding the accumulated per-window waits of broadcasting to every application.
- Listens for Windows display power notifications; if the first attempt isn't confirmed it retries once at most using the desktop window. It stops retrying when new input is detected, respecting a deliberate wake-up by the user.
- Records diagnostics when the system doesn't confirm the screen-off or a call fails, to help locate driver, session or policy problems.

Screen-off only turns off the display; it **never actively sleeps, hibernates or shuts down, and doesn't change the power plan**. The system may still sleep according to its existing plan; for long-running background work, use suitable system sleep settings. The app doesn't intercept the mouse or keyboard, and doesn't guarantee to ignore wake requests from other programs or devices. Windows display state notifications are not the same as measuring each physical monitor's backlight.

## Panel and parameters

```powershell
.\ScreenOff.exe                    # one-click screen off with no window
.\ScreenOff.exe --settings         # panel (Chinese) with delay and lock options
.\ScreenOff.exe --delay 5          # start the screen-off flow after 5 seconds
.\ScreenOff.exe --lock             # lock the PC first, then turn the screen off
.\ScreenOff.exe --idle-ms 1200     # input settle time, 200–5000 ms
.\ScreenOff.exe --help
```

Panel options only apply to the current run. By default it doesn't stay in the background, install a service, add itself to start-up or modify the registry.

## Diagnostics and verification

A Windows GUI program started from the command line may return to the prompt immediately. To wait for it to exit and get the result, use:

```powershell
$p = Start-Process .\ScreenOff.exe -ArgumentList '--self-test' -Wait -PassThru
$p.ExitCode
Get-Content "$env:LOCALAPPDATA\ScreenOff\last-report.txt"
```

| Parameter | Behaviour |
| --- | --- |
| `--diagnose` | Only reads the environment and display state; doesn't turn the screen off |
| `--self-test` | 19 logic tests plus a real unresponsive-window timeout test; doesn't turn the screen off |
| `--test-cycle` | Really turns the screen off and wakes it automatically; passes only if Windows reports it off and then on again |
| `--report path` | Saves the report to the given file; quote paths that contain spaces |

The default report path is `%LOCALAPPDATA%\ScreenOff\last-report.txt`. A normal, confirmed screen-off writes no log. Reports contain no keystrokes — only status, times and call results. `--test-cycle` simulates a tiny back-and-forth mouse movement and has an 8-second automatic wake timer; don't combine it with lock mode.

Exit codes: `0` means the flow ended normally (it may also have been cancelled by user input, or the request was sent without status confirmation), `1` means a parameter or call failure, `2` means the hardware cycle test didn't observe a complete off-and-wake. The `Result` and events in the report are authoritative.

## Building and the full package

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Package.ps1
```

Building uses the .NET Framework C# compiler built into Windows; no .NET SDK or NuGet downloads needed. Output is `dist\ScreenOff.exe`. The full ZIP contains the EXE, source, icon, install script, build scripts, documentation, legacy scripts and a SHA256 checksum list; it is published to the existing repository's Release, keeping the repository's access scope.

The new version's source is in `src\`. The repository's original `.vbs`, `.bat`, `ScreenOff.ps1` and Python build scripts are kept only as 1.x legacy compatibility files; the new desktop shortcut runs the EXE directly. New development and installation steps are in [docs/GUIDE.md](docs/GUIDE.md) (Chinese).

## Uninstall and rollback

Delete the app folder and the desktop shortcut to uninstall. If diagnostics or shortcut backups were created, you can also delete `%LOCALAPPDATA%\ScreenOff`. To roll back, copy the original `.lnk` from that folder's `Backups` back to the desktop and rename it to "一键息屏.lnk"; old app folders are never deleted by this program.

## API reference

- [SendMessageTimeout](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendmessagetimeoutw)
- [Display power state notifications](https://learn.microsoft.com/en-us/windows/win32/power/power-setting-guids)

## License

[AGPL-3.0](LICENSE)
