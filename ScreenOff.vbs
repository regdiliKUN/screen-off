' ScreenOff.vbs - silent launcher for ScreenOff.ps1
' Double-click this file (or the desktop shortcut pointing at it)
' to turn the monitor off with no console window flashing.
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
      "-WindowStyle Hidden -File """ & ps1Path & """ -Quiet"

' 0 = hidden window, False = do not wait for it to finish
sh.Run cmd, 0, False
