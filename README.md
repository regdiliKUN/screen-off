# ScreenOff · 一键息屏

> 电脑挂着 AI 任务不能关，可睡觉时不想屏幕一直亮着 —— 双击一下，屏幕立刻黑掉，任务照跑。

一个零依赖、零系统改动的 Windows 息屏小工具。

![icon](ScreenOff-preview.png)

---

## 为什么用它

| | |
|---|---|
| **不改系统设置** | 不写注册表、不动电源计划、不装服务、不加开机启动项 |
| **不打断任务** | 只关显示器，CPU / GPU 上的推理、训练、下载全部继续 |
| **单文件即用** | 桌面上的启动器自包含，删掉项目文件夹也照样工作 |
| **随时彻底卸载** | 删除文件 = 卸载，磁盘上不留任何残留 |
| **开箱即用** | 不需要 Python、不需要管理员权限、不需要联网 |

## 快速开始

### 方式一：直接用（推荐）

1. 双击 `一键息屏.bat` —— 它会把两个启动器放到你的桌面
   （也可以手动把 `一键息屏.vbs`、`锁屏并息屏.vbs` 复制到桌面）
2. 之后每次想息屏，双击桌面上的 **`一键息屏.vbs`** 即可

| 桌面文件 | 行为 |
|---|---|
| `一键息屏.vbs` | 屏幕立刻关闭 |
| `锁屏并息屏.vbs` | 先锁屏（等同 `Win+L`），再关屏 —— 睡前推荐 |

鼠标一动或按任意键，屏幕立刻亮回来。

### 方式二：带图标的快捷方式

双击 **`创建桌面快捷方式.vbs`**，它会在桌面生成两个带月亮图标的 `.lnk` 快捷方式
（图标取自项目自带的 `ScreenOff.ico`）。生成后可以删掉 `.vbs` 只留 `.lnk`。

### 方式三：命令行

```powershell
# 只息屏
powershell -ExecutionPolicy Bypass -File .\ScreenOff.ps1

# 5 秒后息屏（留出离开座位的时间）
powershell -ExecutionPolicy Bypass -File .\ScreenOff.ps1 -Delay 5

# 锁屏 + 息屏
powershell -ExecutionPolicy Bypass -File .\ScreenOff.ps1 -LockScreen
```

| 参数 | 说明 |
|---|---|
| `-Delay <秒>` | 延迟 N 秒再关屏，默认 `0` |
| `-LockScreen` | 关屏前先锁定工作站（等同 `Win+L`） |
| `-Quiet` | 不输出任何提示 |

## 工作原理

```powershell
SendMessage(HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, MONITOR_OFF)
```

`WM_SYSCOMMAND (0x0112)` + `SC_MONITORPOWER (0xF170)` + 参数 `2`，
这正是 Windows 自己"闲置超时息屏"时发出的那条消息。

- P/Invoke 桩由 `Add-Type` 在**内存中**编译，不落盘
- 进程执行完立即退出，磁盘上不留痕迹
- 不碰电源计划，所以**不会**让电脑进入睡眠 —— 后台任务安全

> 注意：息屏 ≠ 睡眠。如果想让任务整夜跑完，请确保"电源和电池 → 屏幕和睡眠"
> 里的**睡眠时间设为"从不"**，否则系统仍会按自己的计划休眠。

## 项目文件

```
.
├── ScreenOff.ps1              主脚本（支持 -Delay / -LockScreen / -Quiet）
├── ScreenOff.vbs              静默启动器 → ScreenOff.ps1（无窗口闪烁）
├── ScreenOff-Lock.vbs         静默启动器 → ScreenOff.ps1 -LockScreen
├── 一键息屏.bat                备用启动器（.vbs 被策略禁用时使用）
├── 创建桌面快捷方式.vbs         生成带自定义图标的 .lnk
├── ScreenOff.ico              图标（16→256 全尺寸，32bpp）
├── ScreenOff-preview.png      图标预览
├── build_launcher.py          生成 / 部署启动器
├── gen_icon.py                生成图标（纯标准库手写 ICO/PNG）
├── package_release.py         打包发布 zip
├── test_screenoff.py          息屏机制自测（自动唤醒，无侵入）
├── docs/GUIDE.md              从零到推送的完整操作指引
└── LICENSE                    MIT
```

## 开发与构建

只需要 Python 3.9+（**零第三方依赖**，全部使用标准库）。

```bash
# 生成图标（可选，仓库里已包含成品）
python gen_icon.py

# 生成并部署启动器到桌面
python build_launcher.py

# 只在项目内构建，不动桌面
python build_launcher.py --no-deploy

# 打包发布 zip → dist/screen-off-v1.0.0.zip
python package_release.py

# 自测：屏幕会黑 4 秒后自动唤醒
python test_screenoff.py
```

完整的环境准备、依赖安装、打包构建、仓库初始化、提交与推送步骤，
见 **[docs/GUIDE.md](docs/GUIDE.md)**。

## 常见问题

**Q：息屏后我的 AI 任务还在跑吗？**
在。只关闭了显示器背光，CPU / GPU 完全不受影响。前提是系统没有进入睡眠。

**Q：鼠标碰一下就亮了，能保持黑屏吗？**
物理上不可能 —— 任何输入都会唤醒显示器。需要"碰了也要密码"就用 `锁屏并息屏.vbs`。

**Q：笔记本合盖后任务断了？**
把"控制面板 → 电源选项 → 选择关闭盖子的功能 → 接通电源时"改成
**不采取任何操作**。

**Q：杀毒软件报警 / 双击没反应？**
`.vbs` 常被安全软件盯上，放行即可；若被组织策略禁用，改用 `一键息屏.bat`。

**Q：屏幕边缘还有微弱背光？**
笔记本屏幕常见。想要零漏光，直接按显示器/笔记本的电源键。

## 许可

[MIT](LICENSE)
