' ScreenOff-Lock.vbs - silent launcher for ScreenOff.ps1 with -LockScreen
' Locks the workstation first, then turns the monitor off.
' Use this one if you are leaving the desk and want the session secured.
Option Explicit

Dim fso, sh, baseDir, ps1Path, cmd

Set fso = CreateObject("Scripting.FileSystemObject")
Set sh  = CreateObject("WScript.Shell")

baseDir = fso.GetParentFolderName(WScript.ScriptFullName)
ps1Path = fso.BuildPath(baseDir, "ScreenOff.ps1")

If Not fso.FileExists(ps1Path) Then
    MsgBox "ScreenOff.ps1 was not found next to this file." & vbCrLf & _
           "Please keep the two files in the same folder.", 48, "ScreenOff"
    WScript.Quit 1
End If

cmd = "powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass " & _
      "-WindowStyle Hidden -File """ & ps1Path & """ -Quiet -LockScreen"

sh.Run cmd, 0, False
