"""
Build the self-contained desktop launchers.

Why base64 (-EncodedCommand)?
    A .vbs launcher that embeds raw PowerShell would need layers of quote
    escaping. Encoding the payload as UTF-16LE base64 keeps the launcher a
    single clean line and removes every escaping pitfall.

Why UTF-16LE for the .vbs files?
    Windows Script Host reads ANSI .vbs files using the system code page.
    UTF-16LE with BOM is the one encoding every WSH version understands, so
    Chinese file names and messages survive on any system locale.

Usage:
    python build_launcher.py                    # deploy to this user's Desktop
    python build_launcher.py --desktop D:\\tmp   # deploy somewhere else
    python build_launcher.py --no-deploy        # only build into the repo
"""
import argparse
import base64
import ctypes
import os
import sys
from ctypes import wintypes

BASE = os.path.dirname(os.path.abspath(__file__))

# --------------------------------------------------------------------------
# PowerShell payloads
# --------------------------------------------------------------------------
CORE = (
    "$ErrorActionPreference='SilentlyContinue';"
    "Add-Type -Namespace ScreenOff -Name Native -MemberDefinition "
    "'[System.Runtime.InteropServices.DllImport(\"user32.dll\")]"
    "public static extern System.IntPtr SendMessage("
    "System.IntPtr hWnd,uint Msg,System.IntPtr wParam,System.IntPtr lParam);';"
    "[void][ScreenOff.Native]::SendMessage("
    "[System.IntPtr]0xFFFF,0x0112,[System.IntPtr]0xF170,[System.IntPtr]2)"
)

LOCK_PREFIX = (
    "Start-Process -FilePath \"$env:SystemRoot\\System32\\rundll32.exe\" "
    "-ArgumentList 'user32.dll,LockWorkStation' -WindowStyle Hidden;"
    "Start-Sleep -Milliseconds 900;"
)

PS_OFF = CORE
PS_LOCK = LOCK_PREFIX + CORE


def enc(ps: str) -> str:
    """Encode a PowerShell payload the way -EncodedCommand expects it."""
    return base64.b64encode(ps.encode('utf-16-le')).decode('ascii')


def vbs_launcher(title_comment: str, b64: str) -> str:
    return (
        "' " + title_comment + "\r\n"
        "Option Explicit\r\n"
        "Dim sh\r\n"
        "Set sh = CreateObject(\"WScript.Shell\")\r\n"
        "sh.Run \"powershell.exe -NoProfile -NonInteractive " +
        "-ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + b64 +
        "\", 0, False\r\n"
    )


VBS_OFF = vbs_launcher(
    "一键息屏：双击即关闭显示器（不睡眠、不休眠、不影响后台任务）", enc(PS_OFF))
VBS_LOCK = vbs_launcher(
    "锁屏并息屏：先锁定电脑，再关闭显示器", enc(PS_LOCK))

BAT_OFF = (
    "@echo off\r\n"
    "rem Screen off - fallback launcher for when .vbs is blocked by policy\r\n"
    "powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass "
    "-EncodedCommand " + enc(PS_OFF) + "\r\n"
)

# --------------------------------------------------------------------------
# Optional installer: creates .lnk shortcuts carrying the custom icon.
# It runs under the *user's* account when double-clicked, so it is not
# affected by the restrictions a sandboxed agent may run under.
# --------------------------------------------------------------------------
INSTALLER = r'''Option Explicit
' 双击本文件 -> 在桌面生成两个带月亮图标的快捷方式
Dim fso, sh, base, desk, sc, ico, offVbs, lockVbs, win, made

Set fso = CreateObject("Scripting.FileSystemObject")
Set sh  = CreateObject("WScript.Shell")

base = fso.GetParentFolderName(WScript.ScriptFullName)
desk = sh.SpecialFolders("Desktop")
ico  = fso.BuildPath(base, "ScreenOff.ico")
win  = sh.ExpandEnvironmentStrings("%SystemRoot%") & "\System32\wscript.exe"

' Prefer the self-contained launchers already sitting on the Desktop, so the
' shortcut keeps working even if this folder is moved or deleted.
offVbs  = fso.BuildPath(desk, "一键息屏.vbs")
If Not fso.FileExists(offVbs) Then offVbs = fso.BuildPath(base, "ScreenOff.vbs")

lockVbs = fso.BuildPath(desk, "锁屏并息屏.vbs")
If Not fso.FileExists(lockVbs) Then lockVbs = fso.BuildPath(base, "ScreenOff-Lock.vbs")

made = ""

If fso.FileExists(offVbs) Then
    Set sc = sh.CreateShortcut(fso.BuildPath(desk, "一键息屏.lnk"))
    sc.TargetPath       = win
    sc.Arguments        = """" & offVbs & """"
    sc.WorkingDirectory = base
    sc.Description      = "关闭显示器，不睡眠、不影响后台任务"
    sc.WindowStyle      = 7
    If fso.FileExists(ico) Then sc.IconLocation = ico
    sc.Save
    made = made & "  · 一键息屏.lnk" & vbCrLf
End If

If fso.FileExists(lockVbs) Then
    Set sc = sh.CreateShortcut(fso.BuildPath(desk, "锁屏并息屏.lnk"))
    sc.TargetPath       = win
    sc.Arguments        = """" & lockVbs & """"
    sc.WorkingDirectory = base
    sc.Description      = "锁屏后关闭显示器"
    sc.WindowStyle      = 7
    If fso.FileExists(ico) Then sc.IconLocation = ico
    sc.Save
    made = made & "  · 锁屏并息屏.lnk" & vbCrLf
End If

If made = "" Then
    MsgBox "未找到 ScreenOff.vbs / ScreenOff-Lock.vbs。" & vbCrLf & _
           "请把本文件放回项目文件夹后再运行。", 48, "一键息屏"
Else
    MsgBox "已在桌面创建：" & vbCrLf & vbCrLf & made & vbCrLf & _
           "目标文件夹：" & desk, 64, "一键息屏"
End If
'''


# --------------------------------------------------------------------------
# Helpers
# --------------------------------------------------------------------------
def find_desktop() -> str:
    """Return the *real* Desktop folder (handles OneDrive redirection)."""
    CSIDL_DESKTOPDIRECTORY = 0x0010
    SHGFP_TYPE_CURRENT = 0
    try:
        shell32 = ctypes.windll.shell32
        shell32.SHGetFolderPathW.argtypes = [
            wintypes.HWND, ctypes.c_int, wintypes.HANDLE,
            wintypes.DWORD, wintypes.LPWSTR]
        buf = ctypes.create_unicode_buffer(512)
        if shell32.SHGetFolderPathW(
                None, CSIDL_DESKTOPDIRECTORY, None,
                SHGFP_TYPE_CURRENT, buf) == 0 and buf.value:
            return buf.value
    except Exception as exc:                      # pragma: no cover
        print('  ! SHGetFolderPathW failed (%s), falling back' % exc)

    for guess in (os.path.join(os.path.expanduser('~'), 'Desktop'),
                  os.path.join(os.path.expanduser('~'), 'OneDrive', 'Desktop')):
        if os.path.isdir(guess):
            return guess
    return os.path.join(os.path.expanduser('~'), 'Desktop')


def write_text(path, text, encoding):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', encoding=encoding, newline='') as f:
        f.write(text)
    print('  %-40s %7d bytes  [%s]' % (os.path.basename(path),
                                       os.path.getsize(path), encoding))


def main(argv=None):
    ap = argparse.ArgumentParser(
        description='Build / deploy the ScreenOff launchers.')
    ap.add_argument('--desktop', metavar='DIR',
                    help='target Desktop folder (default: auto-detect)')
    ap.add_argument('--no-deploy', action='store_true',
                    help='build into the project folder only, '
                         'do not touch the Desktop')
    args = ap.parse_args(argv)

    desktop = args.desktop or find_desktop()

    print('[1/2] building launchers in the project folder')
    write_text(os.path.join(BASE, '一键息屏.bat'), BAT_OFF, 'utf-8')
    write_text(os.path.join(BASE, '创建桌面快捷方式.vbs'), INSTALLER, 'utf-16')

    if args.no_deploy:
        print('\n[2/2] skipped (--no-deploy)')
        print('Desktop = %s (would have been used)' % desktop)
        return 0

    print('[2/2] deploying to Desktop: %s' % desktop)
    try:
        os.makedirs(desktop, exist_ok=True)
        write_text(os.path.join(desktop, '一键息屏.vbs'), VBS_OFF, 'utf-16')
        write_text(os.path.join(desktop, '锁屏并息屏.vbs'), VBS_LOCK, 'utf-16')
    except OSError as exc:
        print('\nERROR: could not write to the Desktop: %s' % exc)
        print('Hint: use --desktop DIR to pick another folder, '
              'or --no-deploy to skip.')
        return 1

    print('\nDone. Double-click "一键息屏.vbs" on your Desktop to test.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
