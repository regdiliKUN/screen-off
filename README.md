**简体中文** | [English](README.en.md) | [日本語](README.ja.md)

# ScreenOff · 一键息屏 2.0

双击 `ScreenOff.exe`，等待输入静止约 0.8 秒后关闭显示器。移动鼠标或按键即可唤醒。

![图标](ScreenOff-preview.png)

## 使用

从本仓库 Releases 下载 `ScreenOff-v2.0.0-portable.zip`，解压到固定目录（例如 `I:\Tools\ScreenOff`）。双击 EXE 即可运行；EXE 自带图标，单独复制它也能使用。

需要桌面快捷方式时，在 PowerShell 中执行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install-Shortcut.ps1
```

安装脚本保留桌面的“一键息屏.lnk”名称，将目标直接关联到当前目录的 EXE；已有快捷方式先备份到 `%LOCALAPPDATA%\ScreenOff\Backups`。移动应用后需重新运行安装脚本。

支持 Windows 10 / 11，需要系统自带的 .NET Framework 4.x。程序为 AnyCPU 单文件 Windows 应用，不需 Python、PowerShell 运行链或管理员权限；仅创建快捷方式、构建及打包时使用 PowerShell。

## 稳定性改进

- 直接在 EXE 中调用 Windows API，移除日常使用时的 VBS → PowerShell → 动态编译启动链。
- 等待启动点击结束及输入静止；持续输入或按住激活键时最多等待 10 秒，然后取消本次息屏。
- 使用会话内命名互斥锁合并重叠启动，减少连续点击产生的多次请求。
- 向 Shell 窗口发送 `SC_MONITORPOWER`，每次 `SendMessageTimeout` 设置 1500 毫秒超时；避免向所有应用广播造成逐窗口累计等待。
- 监听 Windows 显示电源通知；首次未确认时最多使用桌面窗口重试一次。检测到新输入后停止重试，尊重用户主动唤醒。
- 系统未确认息屏或调用失败时记录诊断，便于定位驱动、会话或策略问题。

息屏只关闭显示器，**不会主动睡眠、休眠、关机，也不更改电源计划**。系统仍可能按原有计划睡眠；需要后台长期运行时，应使用合适的系统睡眠设置。应用不拦截鼠标键盘，也不保证忽略其他程序或设备发出的唤醒请求。Windows 的显示状态通知不等同于逐台物理显示器背光测量。

## 操作面板与参数

```powershell
.\ScreenOff.exe                    # 无窗口一键息屏
.\ScreenOff.exe --settings         # 中文面板，可选延迟与锁屏
.\ScreenOff.exe --delay 5          # 5 秒后进入息屏流程
.\ScreenOff.exe --lock             # 先锁定电脑，再息屏
.\ScreenOff.exe --idle-ms 1200     # 输入静稳时间 200–5000 毫秒
.\ScreenOff.exe --help
```

操作面板的选项只适用于本次运行。默认不常驻后台、不安装服务、不添加开机启动、不修改注册表。

## 诊断与验证

Windows GUI 程序从命令行启动时可能立即返回提示符。需要等待退出并获得结果时使用：

```powershell
$p = Start-Process .\ScreenOff.exe -ArgumentList '--self-test' -Wait -PassThru
$p.ExitCode
Get-Content "$env:LOCALAPPDATA\ScreenOff\last-report.txt"
```

| 参数 | 行为 |
| --- | --- |
| `--diagnose` | 只读取环境及显示状态，不息屏 |
| `--self-test` | 19 项逻辑和真实无响应窗口超时测试，不息屏 |
| `--test-cycle` | 真实息屏并自动唤醒；只有 Windows 报告关闭及随后亮起才通过 |
| `--report 路径` | 将报告保存到指定文件；含空格的路径需加引号 |

默认报告路径为 `%LOCALAPPDATA%\ScreenOff\last-report.txt`。正常且已确认的息屏不写日志。报告不含按键内容，仅包含状态、时间和调用结果。`--test-cycle` 会模拟极小的往返鼠标移动，并带 8 秒自动唤醒计时器；不要与锁屏模式组合。

退出码：`0` 表示流程正常结束（也可能因用户输入取消，或请求已发送但缺乏状态确认），`1` 表示参数或调用失败，`2` 表示硬件循环测试未观察到完整的关闭及唤醒。具体结果以报告中的 `Result` 和事件为准。

## 构建与完整包

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Package.ps1
```

构建使用 Windows 自带的 .NET Framework C# 编译器，无需 .NET SDK 或 NuGet 下载。输出为 `dist\ScreenOff.exe`。完整 ZIP 包含 EXE、源码、图标、安装脚本、构建脚本、说明、历史脚本及 SHA256 校验清单；发布到现有私有仓库的 Release，保持仓库访问范围。

新版本源码位于 `src\`。仓库原有的 `.vbs`、`.bat`、`ScreenOff.ps1`、Python 构建脚本仅保留为 1.x 历史兼容文件；新版桌面快捷方式直接运行 EXE。新的开发及安装步骤见 [docs/GUIDE.md](docs/GUIDE.md)。

## 卸载与回退

删除应用目录和桌面快捷方式即可卸载。若产生过诊断或快捷方式备份，也可删除 `%LOCALAPPDATA%\ScreenOff`。需要回退时，将该目录 `Backups` 中原有 `.lnk` 复制回桌面并改回“一键息屏.lnk”；旧版应用目录不由本程序删除。

## API 参考

- [SendMessageTimeout](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendmessagetimeoutw)
- [显示电源状态通知](https://learn.microsoft.com/en-us/windows/win32/power/power-setting-guids)

## 许可

[AGPL-3.0](LICENSE)
