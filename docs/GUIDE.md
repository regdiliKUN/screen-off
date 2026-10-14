# 从零到推送：ScreenOff 完整操作指引

本文档覆盖 **环境准备 → 依赖安装 → 本地运行 → 打包构建 → 仓库初始化 → 提交 → 推送 GitHub** 的每一步，
每一步都给出可直接复制的命令、参数说明和常见问题的解决办法。
即使你从未用过 Git，也能照着走完全程。

> 全部命令均在 **Windows 10 / 11** 的 **PowerShell** 或 **Git Bash** 中验证。
> 带 `$` 前缀的是 shell 命令，**不要**把 `$` 一起复制进去。

---

## 目录

- [0. 全景流程](#0-全景流程)
- [1. 环境准备](#1-环境准备)
- [2. 获取项目](#2-获取项目)
- [3. 依赖安装](#3-依赖安装)
- [4. 本地运行与验证](#4-本地运行与验证)
- [5. 打包构建](#5-打包构建)
- [6. 初始化本地仓库](#6-初始化本地仓库)
- [7. 创建远程仓库](#7-创建远程仓库)
- [8. 推送到 GitHub](#8-推送到-github)
- [9. 后续维护](#9-后续维护)
- [10. 常见问题](#10-常见问题)
- [11. 命令速查表](#11-命令速查表)

---

## 0. 全景流程

```
① 环境准备          安装 Git / gh / Python，验证版本
        ↓
② 获取项目          git clone 或下载 zip
        ↓
③ 依赖安装          本项目零第三方依赖，只需 Python 3.9+（仅构建脚本需要）
        ↓
④ 本地验证          python test_screenoff.py   → 屏幕黑 4 秒后自动恢复
        ↓
⑤ 打包构建          python build_launcher.py   → 部署桌面启动器
                    python package_release.py  → dist/*.zip
        ↓
⑥ 仓库初始化        git init -b main
                    git config user.name / user.email
                    git add . && git commit
        ↓
⑦ 创建远程仓库      gh repo create  或  GitHub 网页新建
        ↓
⑧ 推送              git push -u origin main
        ↓
⑨ 打标签 / 发布      git tag v1.0.0 && git push --tags
                    gh release create
```

---

## 1. 环境准备

### 1.1 系统要求

| 项目 | 要求 | 说明 |
|---|---|---|
| 操作系统 | Windows 10 / 11 | 依赖 `user32.dll` 的 `SendMessage`，仅 Windows 可用 |
| 权限 | 普通用户 | **不需要管理员权限** |
| 磁盘 | < 5 MB | 项目本体不到 1 MB |
| 网络 | 仅推送时需要 | 本地运行完全离线 |

### 1.2 安装 Git

**方式 A：winget（推荐，Win10 1809+ 自带）**

```powershell
winget install --id Git.Git -e --source winget
```

**方式 B：官网安装包**
下载 <https://git-scm.com/download/win>，一路默认下一步即可。

安装后**必须重开一个终端**，再验证：

```bash
$ git --version
# git version 2.55.0.windows.3
```

### 1.3 安装 GitHub CLI（可选，但强烈推荐）

`gh` 能把「创建远程仓库 + 推送 + 建 Release」压缩成一条命令，省掉手工配置 token 的麻烦。

```powershell
winget install --id GitHub.cli -e --source winget
```

验证并登录：

```bash
$ gh --version
$ gh auth login
```

`gh auth login` 会交互式提问，推荐这样选：

| 提问 | 选择 | 原因 |
|---|---|---|
| What account do you want to log into? | `GitHub.com` | |
| What is your preferred protocol? | `HTTPS` | 无需额外配置 SSH key |
| Authenticate Git with your GitHub credentials? | `Yes` | 之后 `git push` 自动带凭据 |
| How would you like to authenticate? | `Login with a web browser` | 最简单，复制一次性验证码即可 |

登录状态随时可查：

```bash
$ gh auth status
# github.com
#   ✓ Logged in to github.com account <你的用户名> (keyring)
#   - Token scopes: 'gist', 'read:org', 'repo', 'workflow'
```

> **权限要求**：`repo` 是推送仓库的必需权限；`workflow` 仅在你要用 GitHub Actions 时才需要。

### 1.4 安装 Python（可选）

只有**构建脚本**（生成图标、部署启动器、打包 zip）需要 Python。
**最终用户只需要 `.vbs` / `.bat` / `.ps1`，不需要装 Python。**

要求 **Python 3.9 或更高**：

```powershell
winget install --id Python.Python.3.13 -e --source winget
```

验证：

```bash
$ python --version
# Python 3.13.x
```

### 1.5 一次性验证环境

```bash
$ git --version
$ gh --version
$ python --version
```

三条都返回版本号即可继续。

---

## 2. 获取项目

### 2.1 克隆（推荐）

```bash
$ git clone https://github.com/regdiliKUN/screen-off.git
$ cd screen-off
```

| 参数 | 含义 |
|---|---|
| `git clone <URL>` | 把远程仓库完整复制到本地，并自动配好 `origin` 远程 |
| `cd screen-off` | 进入项目目录，后续命令都在这里执行 |

### 2.2 下载 zip

如果只是想在本地跑一下、不打算推送，可以点仓库页面的 **Code → Download ZIP**，
解压后进入目录即可。这种方式的缺点是**没有 Git 历史**，无法直接推送。

---

## 3. 依赖安装

**本项目零第三方依赖。** 所有 Python 脚本只用标准库（`ctypes` / `zipfile` / `base64` / `argparse`），
不需要 `pip install` 任何东西，也不需要 `requirements.txt`。

运行侧同理：`ScreenOff.ps1` 只调用 Windows 自带的 PowerShell 5.1，
`.vbs` 由系统自带的 Windows Script Host 执行。

### 如果你仍想用虚拟环境（推荐习惯）

```bash
$ python -m venv .venv
$ .venv\Scripts\activate
(.venv) $ python -m pip install --upgrade pip
```

| 命令 | 说明 |
|---|---|
| `python -m venv .venv` | 在当前目录创建名为 `.venv` 的隔离环境 |
| `.venv\Scripts\activate` | 激活（Git Bash 用 `.venv/Scripts/activate`） |
| `deactivate` | 退出虚拟环境 |

`.venv/` 已在 `.gitignore` 中，不会被提交。

---

## 4. 本地运行与验证

### 4.1 自测息屏机制

```bash
$ python test_screenoff.py
```

脚本会在 2 秒后关闭显示器、6 秒后模拟鼠标移动自动唤醒，
**全程无侵入**，用于确认你的机器支持这条 API：

```
TEST: monitor will go dark at t=2s and come back at t=6s
[t=2s] SendMessageW(HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, 2)
[t=6s] waking up via simulated mouse movement ...
TEST DONE - if the screen blinked, the mechanism works.
```

### 4.2 手动运行主脚本

```bash
$ powershell -ExecutionPolicy Bypass -File .\ScreenOff.ps1
```

| 参数 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `-Delay` | int | `0` | 延迟 N 秒后关屏，给自己留离开座位的时间 |
| `-LockScreen` | switch | 关 | 先锁屏（`Win+L` 等效）再关屏 |
| `-Quiet` | switch | 关 | 不输出任何控制台信息 |

`-ExecutionPolicy Bypass` 的作用是**只对本次调用**放行脚本执行，
不会永久修改系统的执行策略 —— 与本工具"不碰系统设置"的设计一致。

### 4.3 部署到桌面

```bash
$ python build_launcher.py
```

脚本会自动探测真实的桌面路径（`SHGetFolderPathW`，能正确处理 OneDrive 桌面重定向），
并在桌面生成两个**自包含**启动器：

- `一键息屏.vbs`
- `锁屏并息屏.vbs`

| 参数 | 说明 |
|---|---|
| `--desktop DIR` | 指定目标目录，例如 `--desktop D:\tmp` |
| `--no-deploy` | 只在项目目录内构建，不写桌面 |

> **自包含是什么意思？** PowerShell 载荷以 UTF-16LE Base64 内嵌在 `.vbs` 里，
> 所以桌面上的这两个文件**不依赖项目文件夹**，随便移动都不会失效。

---

## 5. 打包构建

### 5.1 重新生成图标（可选）

仓库里已包含成品 `ScreenOff.ico`，想改图案才需要重跑：

```bash
$ python gen_icon.py
```

输出：

| 文件 | 说明 |
|---|---|
| `ScreenOff.ico` | 含 16 / 24 / 32 / 48 / 64 / 128 / 256 全尺寸，32bpp BGRA |
| `ScreenOff-preview.png` | 256×256 预览图，用于 README 展示 |

纯标准库手写 ICO / PNG（`struct` + `zlib`），**不需要 Pillow**。

### 5.2 生成启动器

```bash
$ python build_launcher.py
```

生成 4 个文件：`一键息屏.bat`、`创建桌面快捷方式.vbs`（项目内），
以及桌面上的 `一键息屏.vbs`、`锁屏并息屏.vbs`。

### 5.3 打包发布 zip

```bash
$ python package_release.py
```

输出：

```
Packaged 13 files  (398.2 KB raw)
Archive : C:\...\screen-off\dist\screen-off-v1.0.0.zip
Size    : 379.1 KB
Built   : 2026-10-15 02:05:31
```

| 参数 | 默认 | 说明 |
|---|---|---|
| `--version` | 读 `VERSION` 文件 | 决定压缩包文件名 |
| `--out` | `./dist` | 输出目录 |

脚本会自动排除 `.git/`、`__pycache__/`、`dist/`、`.workbuddy-ai/` 等目录，
以及 `Thumbs.db`、`*.log` 等垃圾文件。`dist/` 已在 `.gitignore` 中 ——
**发布包通过 GitHub Releases 分发，不进版本库**。

---

## 6. 初始化本地仓库

> 如果你是 `git clone` 下来的，**跳过本节**，仓库已经初始化好了。

### 6.1 初始化

```bash
$ cd screen-off
$ git init -b main
```

| 参数 | 说明 |
|---|---|
| `git init` | 在当前目录创建 `.git/`，开始版本管理 |
| `-b main` | 初始分支名直接定为 `main`（Git 2.28+ 支持），避免后续 `master → main` 改名 |

### 6.2 配置提交身份（必做）

**没有这一步，`git commit` 会直接报错**：

```
*** Please tell me who you are.
fatal: unable to auto-detect email address
```

```bash
$ git config user.name  "regdiliKUN"
$ git config user.email "121657779+regdiliKUN@users.noreply.github.com"
```

| 作用域 | 命令 | 适用场景 |
|---|---|---|
| 本仓库 | `git config user.name ...` | **推荐**，不影响其他项目 |
| 全局 | `git config --global user.name ...` | 所有仓库共用 |
| 查看 | `git config --list --show-origin` | 确认当前生效值 |

> **邮箱隐私**：用 GitHub 提供的 `noreply` 地址（`<用户ID>+<用户名>@users.noreply.github.com`）
> 可以避免把真实邮箱写进提交记录。
> 用户 ID 查询：`gh api user --jq .id`

### 6.3 检查将要提交的内容

```bash
$ git status
$ git add -A
$ git status
```

`git add -A` 会把**所有**变更（含新增、修改、删除）加入暂存区。
执行前务必确认 `.gitignore` 生效 —— 不应看到 `dist/`、`__pycache__/`、`.workbuddy-ai/`。

想单独确认被忽略的文件：

```bash
$ git status --ignored
```

### 6.4 提交

```bash
$ git commit -m "feat: ScreenOff 一键息屏工具 v1.0.0

- 基于 WM_SYSCOMMAND/SC_MONITORPOWER 广播息屏，零系统改动
- 自包含 VBS 启动器（PowerShell 载荷内嵌为 UTF-16LE Base64）
- 手写 ICO/PNG 图标生成器，纯标准库零依赖
- 提供 -Delay / -LockScreen / -Quiet 参数
- 附完整操作指引 docs/GUIDE.md"
```

| 参数 | 说明 |
|---|---|
| `-m "..."` | 提交信息。多行用**双引号包裹**，第一行写摘要 |
| `-a` | 自动暂存已跟踪文件的修改（新文件仍需 `git add`） |
| `--amend` | 修改上一条提交（**已推送的提交不要 amend**） |

**约定式提交前缀**（非强制，但可读性好）：

| 前缀 | 含义 |
|---|---|
| `feat:` | 新功能 |
| `fix:` | 修 bug |
| `docs:` | 只改文档 |
| `chore:` | 杂项（构建、依赖） |
| `refactor:` | 重构，行为不变 |

---

## 7. 创建远程仓库

### 7.1 方式 A：gh CLI（一条命令搞定）

```bash
$ gh repo create screen-off --private --source=. --remote=origin --push
```

| 参数 | 说明 |
|---|---|
| `screen-off` | 仓库名；也可以写成 `owner/name` 指定归属 |
| `--private` | 私有仓库。公开用 `--public` |
| `--source=.` | 用当前目录作为仓库源，**保留已有本地提交** |
| `--remote=origin` | 自动添加名为 `origin` 的远程 |
| `--push` | 创建完立即推送当前分支 |

若仓库已存在、只想关联：

```bash
$ git remote add origin https://github.com/<用户名>/screen-off.git
```

### 7.2 方式 B：网页新建 + 手动关联

1. 打开 <https://github.com/new>
2. 填 Repository name（如 `screen-off`），选择 Public / Private
3. **不要**勾选 "Add a README file" / ".gitignore" / "license"
   —— 否则远程会先有一个提交，推送时会产生冲突
4. 点 Create repository，然后：

```bash
$ git remote add origin https://github.com/<用户名>/screen-off.git
$ git remote -v      # 验证
```

### 7.3 认证方式详解

| 方式 | 配置 | 适用 |
|---|---|---|
| **gh CLI** | `gh auth login` | 最省事，`git push` 自动带凭据 |
| **HTTPS + PAT** | 见下 | 没有 gh 时使用 |
| **SSH key** | `ssh-keygen -t ed25519 -C "邮箱"` | 长期使用，免输密码 |

**HTTPS + 个人访问令牌（PAT）**

1. <https://github.com/settings/tokens> → Generate new token (classic)
2. 勾选 `repo` 权限，生成后**立刻复制**（只显示一次）
3. 首次 `git push` 弹出登录框时：
   - 用户名：GitHub 用户名
   - 密码：**粘贴 PAT**（不是账号密码 —— GitHub 早已禁用密码推送）

保存凭据避免反复输入：

```bash
$ git config --global credential.helper manager
```

---

## 8. 推送到 GitHub

### 8.1 确认远程与分支

```bash
$ git remote -v
$ git branch
```

### 8.2 首次推送

```bash
$ git push -u origin main
```

| 参数 | 说明 |
|---|---|
| `-u` / `--set-upstream` | 把本地 `main` 与远程 `origin/main` 绑定，之后直接 `git push` 即可 |
| `origin` | 远程仓库别名 |
| `main` | 要推送的本地分支名 |

推送成功输出类似：

```
To https://github.com/regdiliKUN/screen-off.git
 * [new branch]      main -> main
branch 'main' set up to track 'origin/main'.
```

### 8.3 打标签 + 发布 Release

```bash
$ git tag -a v1.0.0 -m "ScreenOff v1.0.0 - 首个正式版本"
$ git push origin v1.0.0

$ gh release create v1.0.0 dist/screen-off-v1.0.0.zip \
    --title "ScreenOff v1.0.0" \
    --notes "零系统改动的一键息屏工具。下载 zip 解压后双击 一键息屏.vbs 即可使用。"
```

| 参数 | 说明 |
|---|---|
| `-a` | 创建带注释的标签（推荐，会记录创建者和时间） |
| `--notes` | Release 说明；用 `--notes-file FILE` 可从文件读取 |
| 附件路径 | 直接跟在标签名后面，自动作为 Release 资产上传 |

---

## 9. 后续维护

### 9.1 日常提交流程

```bash
$ git status                 # 看改了什么
$ git add -A                 # 暂存
$ git commit -m "fix: ..."   # 提交
$ git push                   # 推送（已设过 -u，无需再写参数）
```

### 9.2 发布新版本

```bash
$ echo 1.0.1 > VERSION                  # 更新版本号
$ python package_release.py             # 重新打包
$ git add -A && git commit -m "chore: bump to v1.0.1"
$ git tag -a v1.0.1 -m "ScreenOff v1.0.1"
$ git push && git push origin v1.0.1
$ gh release create v1.0.1 dist/screen-off-v1.0.1.zip --title "ScreenOff v1.0.1" --notes "修复 xxx"
```

### 9.3 撤销与回退

| 场景 | 命令 |
|---|---|
| 撤销工作区修改 | `git restore <文件>` |
| 取消暂存 | `git restore --staged <文件>` |
| 修改最近一次提交信息 | `git commit --amend -m "新信息"` |
| 回退到某次提交（保留改动） | `git reset --soft <commit>` |
| 强制覆盖远程（**危险**） | `git push --force-with-lease` |

---

## 10. 常见问题

### Q1. `git commit` 报 "Please tell me who you are"

没配身份。见 [6.2](#62-配置提交身份必做)：

```bash
$ git config user.name  "你的用户名"
$ git config user.email "你的邮箱"
```

### Q2. `git push` 报 `src refspec main does not match any`

本地分支名不是 `main`。检查并改名：

```bash
$ git branch                       # 看当前分支名
$ git branch -M main               # 强制改名为 main
$ git push -u origin main
```

### Q3. `git push` 报 `rejected - non-fast-forward`

远程有本地没有的提交（通常是网页新建仓库时勾选了 README）。

```bash
$ git pull --rebase origin main    # 把远程提交拉下来垫在下面
$ git push
```

如果确认远程内容无用、要以本地为准：

```bash
$ git push --force-with-lease origin main
```

> `--force-with-lease` 比 `--force` 安全：远程被别人更新过时会拒绝推送，避免覆盖他人提交。

### Q4. `git push` 报 `Support for password authentication was removed`

GitHub 不再支持账号密码推送。用 PAT 或 `gh auth login`，见 [7.3](#73-认证方式详解)。

### Q5. 中文文件名显示成 `\346\226\207\344\273\266`

Git 默认转义非 ASCII 文件名：

```bash
$ git config --global core.quotepath false
```

### Q6. 每次提交都警告 `LF will be replaced by CRLF`

Windows 换行符转换提示，无害。想彻底静默：

```bash
$ git config --global core.autocrlf true
```

本项目的 `.gitattributes` 已按文件类型锁定换行符（`.ps1` / `.bat` 强制 CRLF），
所以即使全局设置不同，仓库里的文件也不会被改坏。

### Q7. VBS 双击没反应 / 提示"没有权限"

1. 确认杀毒软件没有拦截 —— `.vbs` 常被误报，加入白名单即可
2. 组策略禁用脚本时，改用 `一键息屏.bat`
3. 检查文件关联是否被改：

```powershell
assoc .vbs
# 期望输出：.vbs=VBSFile
```

### Q8. PowerShell 报 `无法加载文件 ... 因为在此系统上禁止运行脚本`

执行策略限制。两种办法：

```powershell
# 只对当前这次调用放行（推荐，不修改系统设置）
powershell -ExecutionPolicy Bypass -File .\ScreenOff.ps1

# 或查看当前策略
Get-ExecutionPolicy -List
```

**不要**为了省事直接 `Set-ExecutionPolicy Unrestricted` —— 那会永久降低系统安全性，
与本工具的设计理念相悖。

### Q9. `python` 命令找不到

```bash
$ python --version
# 若报 "不是内部或外部命令"：
$ py --version          # 试试 py 启动器
$ where python          # 查安装路径
```

装完 Python 记得**重开终端**刷新 PATH。安装时勾选 "Add Python to PATH"。

### Q10. `gh repo create` 报 `already exists`

同名仓库已存在。换名字，或直接关联已有的：

```bash
$ git remote add origin https://github.com/<用户名>/screen-off.git
$ git push -u origin main
```

### Q11. 推送卡住 / 超时

国内网络常见。方案：

```bash
# 走代理（端口按自己的改）
$ git config --global http.proxy  http://127.0.0.1:7890
$ git config --global https.proxy http://127.0.0.1:7890

# 用完取消
$ git config --global --unset http.proxy
$ git config --global --unset https.proxy
```

或用 SSH 方式（`git@github.com:...`）走 22 端口，通常更稳。

### Q12. `ScreenOff.ico` 有 372 KB，会不会太大？

不会。GitHub 单文件上限 100 MB。图标偏大是因为包含 256×256 的 32bpp 位图，
压缩后实际只有几十 KB。

### Q13. 息屏后任务真的不会断吗？

会断的只有**睡眠 / 休眠**。本工具不碰电源计划，所以不会主动让系统睡眠。
但系统自身的"睡眠超时"仍然生效，请确认：

`设置 → 系统 → 电源和电池 → 屏幕和睡眠 → 接通电源时，进入睡眠状态 = 从不`

检查有没有程序在阻止睡眠：`powercfg /requests`

---

## 11. 命令速查表

```bash
# ---------- 环境 ----------
git --version                          # 验证 Git
gh --version                           # 验证 gh
gh auth login                          # 登录 GitHub
gh auth status                         # 查看登录状态
python --version                       # 验证 Python

# ---------- 本地使用 ----------
python test_screenoff.py               # 自测息屏（自动唤醒）
python build_launcher.py               # 部署桌面启动器
python build_launcher.py --no-deploy   # 只在项目内构建
python gen_icon.py                     # 重新生成图标
python package_release.py              # 打包 zip

# ---------- 仓库初始化 ----------
git init -b main                       # 初始化，分支名 main
git config user.name  "用户名"          # 配置提交身份（本仓库）
git config user.email "邮箱"
git status                             # 查看变更
git add -A                             # 暂存全部
git commit -m "feat: 说明"              # 提交

# ---------- 远程 ----------
git remote add origin <URL>            # 关联远程
git remote -v                          # 查看远程
git push -u origin main                # 首次推送
git push                               # 后续推送

# ---------- 发布 ----------
git tag -a v1.0.0 -m "说明"             # 打标签
git push origin v1.0.0                 # 推送标签
gh release create v1.0.0 <附件> --title "" --notes ""

# ---------- 排查 ----------
git log --oneline --graph --all        # 提交历史
git status --ignored                   # 查看被忽略的文件
git config --list --show-origin        # 查看全部配置来源
git config --global core.quotepath false   # 中文文件名正常显示
```

---

## 附：一键完成（复制即用）

已经装好 Git / gh / Python 的情况下，从头到尾只需要这些：

```bash
# 1) 初始化并提交
git init -b main
git config user.name  "regdiliKUN"
git config user.email "121657779+regdiliKUN@users.noreply.github.com"
git add -A
git commit -m "feat: ScreenOff 一键息屏工具 v1.0.0"

# 2) 打包
python package_release.py

# 3) 创建远程仓库并推送
gh repo create screen-off --private --source=. --remote=origin --push

# 4) 发布
git tag -a v1.0.0 -m "ScreenOff v1.0.0"
git push origin v1.0.0
gh release create v1.0.0 dist/screen-off-v1.0.0.zip --title "ScreenOff v1.0.0" --notes "首个正式版本"
```

---

**许可**：[MIT](../LICENSE)
