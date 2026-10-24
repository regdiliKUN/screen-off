# ScreenOff 2.0 开发与部署

## 构建

在 Windows 10 / 11 上进入源码目录，运行 `Build.ps1`。它调用系统 .NET Framework 的 `csc.exe` 编译 `src/*.cs`，嵌入图标和不提权 manifest，生成 `dist/ScreenOff.exe`。任何编译警告都视为构建失败。

## 验证

使用 `Start-Process -Wait -PassThru` 等待 GUI EXE 退出，检查退出码及报告：

```powershell
$p = Start-Process .\dist\ScreenOff.exe -ArgumentList '--self-test' -Wait -PassThru
if ($p.ExitCode -ne 0) { throw 'Self-test failed' }
Get-Content "$env:LOCALAPPDATA\ScreenOff\last-report.txt"
```

`--self-test` 不息屏，包含输入静稳、持续输入取消、鼠标按下、主动唤醒后不重试、桌面回退、重试次数、失败报告、锁屏失败、倒计时、tick 回绕、参数验证、互斥锁，以及一个真实的无响应测试窗口。测试窗口会等待 1800 毫秒，原生消息发送必须在 1200 毫秒内返回，指定超时为 200 毫秒。

`--diagnose` 只读取显示状态。`--test-cycle` 短暂息屏后自动唤醒，并要求收到 `display=0` 和随后 `display=1` 的系统通知。运行前告知正在使用这台电脑的人。该测试不锁屏，也不改电源计划。

## 部署

将完整包解压到稳定的目录，运行 `Install-Shortcut.ps1`。可通过 `-ExePath` 指定已构建的 EXE，通过 `-DesktopDirectory` 指定桌面目录。安装脚本备份原快捷方式，写入后读取验证，失败时恢复原快捷方式。不要将本机绝对路径或 `.lnk` 提交到仓库。

## 打包与发布

运行 `Package.ps1`，生成包含全部应用文件及源码的便携 ZIP，并同时输出 SHA256 文件。脚本先执行自测，失败不打包。

Git 中提交源码、说明、图标、构建及安装脚本；EXE 和 ZIP 放入 GitHub Release。发布到现有仓库，不修改仓库可见性。发布前检查 `git diff --check`、完整包内容及 EXE 哈希。

## 设计边界

`Core.cs` 定义可模拟的流程及 OS 接口；`Native.cs` 实现消息发送、输入时间和电源通知；`Program.cs` 提供无窗口入口、临时操作面板、互斥锁及报告；`Tests.cs` 是可随 EXE 离线运行的自测。

原生发送仅针对 Shell 或桌面窗口，不能对任意应用广播。一次回退前必须检查是否有新的用户输入。应用不阻止唤醒，不设置电源计划，不承诺物理显示器均已断电。硬件状态确认来源是 Windows 电源通知。
