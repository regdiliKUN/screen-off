[CmdletBinding()]
param(
    [string]$ExePath = (Join-Path $PSScriptRoot 'ScreenOff.exe'),
    [string]$DesktopDirectory = [Environment]::GetFolderPath('Desktop')
)
$ErrorActionPreference = 'Stop'
$resolved = (Resolve-Path -LiteralPath $ExePath).Path
if ([IO.Path]::GetExtension($resolved) -ne '.exe') { throw 'ExePath must point to ScreenOff.exe.' }
if (!(Test-Path -LiteralPath $DesktopDirectory -PathType Container)) { throw 'Desktop directory does not exist.' }
$linkPath = Join-Path $DesktopDirectory '一键息屏.lnk'
$backupPath = $null
if (Test-Path -LiteralPath $linkPath) {
    $backupDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'ScreenOff\Backups'
    New-Item -ItemType Directory -Path $backupDirectory -Force | Out-Null
    $backupPath = Join-Path $backupDirectory ('一键息屏-' + [DateTime]::Now.ToString('yyyyMMdd-HHmmss-fff') + '.lnk')
    Copy-Item -LiteralPath $linkPath -Destination $backupPath
}
try {
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($linkPath)
    $link.TargetPath = $resolved
    $link.Arguments = ''
    $link.WorkingDirectory = Split-Path -LiteralPath $resolved
    $link.IconLocation = $resolved + ',0'
    $link.Description = '关闭显示器；等待输入静止，不主动睡眠，后台任务继续'
    $link.WindowStyle = 1
    $link.Save()
    $check = $shell.CreateShortcut($linkPath)
    if ($check.TargetPath -ne $resolved -or $check.Arguments -ne '') { throw 'Shortcut read-back verification failed.' }
} catch {
    if ($backupPath) { Copy-Item -LiteralPath $backupPath -Destination $linkPath -Force }
    throw
}
Write-Output "Shortcut: $linkPath"
Write-Output "Target: $resolved"
if ($backupPath) { Write-Output "Backup: $backupPath" }
