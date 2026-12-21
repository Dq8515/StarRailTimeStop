# 崩铁时停（StarRailTimeStop）

[![Release](https://img.shields.io/github/v/release/Dq8515/StarRailTimeStop)](https://github.com/Dq8515/StarRailTimeStop/releases/latest)
[![License: GPL-3.0](https://img.shields.io/badge/license-GPL--3.0-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-6f42c1.svg)](#系统要求)

把《崩坏：星穹铁道》PC 版手柄的终结技预输入时停映射到键鼠。

程序只在 `StarRail.exe` 位于前台时工作。其他窗口位于前台时，它不拦截输入，也不发送虚拟手柄信号。

![界面截图](docs/screenshot.png)

## 下载

前往 [Releases](https://github.com/Dq8515/StarRailTimeStop/releases/latest) 下载：

| 版本 | 文件名 | 说明 |
| --- | --- | --- |
| 安装版 | `StarRailTimeStop-v<版本>-Setup.exe` | 按当前用户安装，附带快捷方式和卸载器。缺少 ViGEmBus 时可以运行随包的官方驱动安装程序。 |
| 便携版 | `StarRailTimeStop-v<版本>-Portable.zip` | 解压后直接运行。压缩包内附带官方 ViGEmBus 驱动安装程序。 |
| 校验和 | `SHA256SUMS.txt` | 安装版和便携版的 SHA-256 校验值。 |

`<版本>` 是发布版本号，例如 `v1.0.0`。

> 本项目没有代码签名证书。Windows SmartScreen 可能提示“未知发布者”。下载后可以用 `SHA256SUMS.txt` 校验文件。

## 系统要求

- Windows 10 / 11 x64。
- .NET Framework 4.8。Windows 11 和较新的 Windows 10 已经自带；旧版 Windows 10 可能需要安装。
- [ViGEmBus](https://github.com/nefarius/ViGEmBus) 驱动。安装版可以随安装一起运行官方 1.22 驱动安装程序；便携版压缩包内也附带该安装程序。
- 《崩坏：星穹铁道》PC 版，游戏进程名为 `StarRail.exe`。

## 默认映射

| 你按的键 | 虚拟手柄输出 | 作用 |
| --- | --- | --- |
| 鼠标上侧键（X2，按住） | LT | 打开终结技选择，进入时停状态 |
| 按住上侧键 + `1` | X | 角色 1 终结技 |
| 按住上侧键 + `2` | Y | 角色 2 终结技 |
| 按住上侧键 + `3` | A | 角色 3 终结技 |
| 按住上侧键 + `4` | B | 角色 4 终结技 |

不按上侧键时，`1`、`2`、`3`、`4` 会原样传给游戏，键盘大招照常可用。

## 使用方法

1. 按下载的版本解压或安装：
   - 安装版：运行 `StarRailTimeStop-v<版本>-Setup.exe`，按安装程序提示完成安装。
   - 便携版：解压 `StarRailTimeStop-v<版本>-Portable.zip`。如果系统没有安装 ViGEmBus，先运行压缩包内的 `ViGEmBus_1.22.0_x64_x86_arm64.exe`。
2. 启动「崩铁时停」。首次启动会在 UAC 提示中请求管理员权限，请选择「是」。右上角状态显示「等待崩铁窗口」或「映射已生效」。
3. 进入游戏战斗。终结技就绪后，按住鼠标上侧键，再按 `1`～`4` 选择对应角色的终结技。
4. 松开上侧键会取消终结技选择。
5. 退出程序时，虚拟手柄会被移除。

按住上侧键期间，其他原始键鼠输入可能让游戏切回键鼠模式并关闭时停。建议按住上侧键时只按 `1`～`4`。

### 系统托盘

程序运行时，Windows 右下角通知区域会显示小黑塔图标。若任务栏没有显示，请展开「显示隐藏的图标」。

- 鼠标悬停可查看当前状态，双击左键可打开主窗口。
- 右键选择「隐藏窗口」可回到后台，映射继续工作。
- 右键选择「退出」或点击窗口关闭按钮会结束程序并移除虚拟手柄，保留下次登录时的启动设置。

### 开机自启动

界面底部的「开机自启动（隐藏运行）」默认关闭。

- 勾选后，程序会创建一个名为 `StarRailTimeStop` 的 Windows 计划任务，在登录 Windows 后以最高权限在后台隐藏运行，不显示主窗口，保留托盘图标，无需再次确认 UAC。隐藏运行时仍然只在 `StarRail.exe` 位于前台时映射输入。
- 隐藏运行后再次启动程序，会显示已有的窗口，不会重复启动第二个实例，也不会再次弹出 UAC。
- 取消勾选会删除这个计划任务。
- 开机自启动任务使用当前程序路径。移动便携版文件夹后，需要重新勾选一次。

### 修改映射

- 点击对应行右侧的「修改」，再按下新的键盘键或鼠标键。
- 按 `Esc` 取消修改。
- 重复的按键会被拒绝。
- 修改会自动保存到程序同目录的 `mapping.ini`。
- 点击「恢复默认」会还原默认映射。
- 删除 `mapping.ini` 也会恢复默认映射。

## 安装版说明

- 默认安装位置：`%LocalAppData%\Programs\StarRailTimeStop`。可改用空文件夹、仅保留 `mapping.ini` 的文件夹或当前用户已登记的安装目录。
- 默认创建桌面快捷方式和开始菜单快捷方式，可以取消勾选。
- 如果系统没有安装 ViGEmBus，安装程序可以运行随包的官方 ViGEmBus 1.22 安装程序。安装驱动时会弹出 UAC 提示。
- 升级安装不会覆盖已有的 `mapping.ini` 和开机自启动设置。
- 安装器不会修改开机自启动设置；需要在程序界面勾选「开机自启动（隐藏运行）」。
- 卸载：在 Windows「设置 → 应用」中卸载，或运行安装目录中的 `Uninstall.exe`。
- 升级或卸载会先请求安装目录中的程序退出。关闭程序或清理自启动任务时可能需要管理员授权。取消授权、退出超时或自启动清理失败时，操作会停止，解决问题后可以重试。
- 卸载只删除安装清单中的文件、指向该程序的快捷方式与启动项，以及本次安装的卸载记录。保留 `mapping.ini`、个人文件、非空文件夹和 ViGEmBus 驱动。

## 从源码构建

需要：

- Windows 10 / 11 x64。
- Git for Windows（提供 Git Bash 和 `sha256sum`）。
- Windows 自带的 .NET Framework 4.x C# 编译器 `csc.exe`。

编译主程序（参数是版本号）：

```bash
./build.sh 1.0.0
```

输出文件在仓库根目录：

- `StarRailTimeStop.exe`
- `ViGEmClient.dll`

生成发行包（参数是发布标签，可以写 `v1.0.0` 或 `1.0.0`）：

```bash
./scripts/build_release.sh v1.0.0
```

输出文件在 `dist/`，文件名中的 `<版本>` 是发布标签：

- `StarRailTimeStop-v<版本>-Setup.exe`
- `StarRailTimeStop-v<版本>-Portable.zip`
- `SHA256SUMS.txt`

构建过程不使用 Inno Setup、NSIS、7-Zip 等外部工具。安装器、卸载器和压缩包工具都由本仓库源码编译。

## 项目结构

```text
StarRailTimeStop/
├─ .github/                   CI、发布工作流、issue 模板和 PR 模板
├─ src/                       主程序源码（C# WinForms，C# 5 语法）
├─ installer/                 原生安装器和卸载器源码
├─ assets/                    图标、应用清单、图标来源说明
├─ vendor/ViGEmClient/        ViGEmClient.dll 与 MIT 许可证
├─ vendor/ViGEmBus/           官方 ViGEmBus 1.22 安装程序与 BSD-3-Clause 许可证
├─ tools/ZipBuilder.cs        便携版压缩包工具
├─ scripts/build_release.sh   生成安装版、便携版和校验和
├─ docs/                      界面截图与各版本发布说明
├─ build.sh                   编译主程序
├─ CHANGELOG.md               更新日志
├─ LICENSE                    GNU GPL v3.0
└─ THIRD-PARTY-NOTICES.md     第三方组件与图标声明
```

## 工作原理与安全说明

- 使用 Windows 低级键盘钩子和鼠标钩子（`WH_KEYBOARD_LL`、`WH_MOUSE_LL`）监听映射键。
- 只在 `StarRail.exe` 位于前台时拦截映射键，并通过 ViGEmClient 向 ViGEmBus 创建的虚拟 Xbox 360 手柄发送 `LT`、`X`、`Y`、`A`、`B`。
- 程序没有任何网络请求，没有遥测，不读取游戏内存，不修改游戏文件。
- 游戏可能以管理员权限运行。Windows 会阻止普通权限程序读取高权限窗口的输入，因此本程序需要管理员权限运行。首次手动启动会弹出 UAC 提示。
- 勾选「开机自启动（隐藏运行）」时，会在 Windows 任务计划程序中创建名为 `StarRailTimeStop` 的登录触发器任务，使用最高权限在登录后隐藏启动，不弹 UAC。取消勾选或卸载只清理指向当前程序的任务。旧版写入 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 且指向同一路径的启动项也会一并清理。
- 主程序清单仍为 `asInvoker`。程序启动时检查自身权限；没有管理员权限且没有已运行的实例时，通过 UAC 重新启动自己。这样后台已有隐藏实例时，手动启动可以只显示已有窗口而不重复弹 UAC。
- 安装 ViGEmBus 驱动时也需要管理员权限。

## 常见问题

**状态一直显示「等待崩铁窗口」**

确认游戏已经启动，进程名是 `StarRail.exe`，并且游戏窗口位于前台。

**状态显示「手柄重连中」**

检测到手柄断开后，程序会立即尝试重连。若未成功，或登录时驱动尚未就绪，程序会每隔约 3 秒重试一次。重连期间原始键鼠输入照常传递，恢复后请松开并重新按下映射键。

若一直无法连接，请确认 ViGEmBus 驱动已经安装并启动。可运行安装版并选择安装驱动，或运行便携版附带的 `ViGEmBus_1.22.0_x64_x86_arm64.exe`。

**重启后或手动启动后，按键没有反应**

确认程序以管理员权限运行。如果游戏以管理员权限运行，本工具也必须以管理员权限运行。开机自启动任务会以最高权限隐藏在后台运行；如果没有后台实例，手动启动时请在 UAC 提示中点击「是」。

**虚拟手柄正常，但按住上侧键没有时停**

确认要释放的终结技已经就绪。按住上侧键后按 `1`～`4`。如果仍然无效，先用键盘直接释放一次终结技，确认游戏内输入模式正常。

**改键没有反应**

确认按下的键没有被其他行占用。也可以删除 `mapping.ini` 后重启程序，恢复默认映射。

**SmartScreen 提示未知发布者**

发行包没有代码签名。项目源代码完全公开，可用 `SHA256SUMS.txt` 校验下载文件。

## 反馈

遇到问题或有改进建议，请到 [Issues](https://github.com/Dq8515/StarRailTimeStop/issues) 提交。提交前请先查看上面的常见问题。

## 许可证与声明

- 本项目源代码使用 [GNU General Public License v3.0](LICENSE) 授权。
- 第三方组件和图标声明见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
- 本项目是非官方同人工具，与米哈游 / HoYoverse 没有关联。
- 小黑塔角色图标来自《崩坏：星穹铁道》，版权归米哈游 / HoYoverse 所有，仅用于非商业同人工具，不包含在 GPL-3.0 授权范围内。

## English summary

StarRailTimeStop is a small Windows tool for Honkai: Star Rail. It maps your mouse and keyboard to a virtual Xbox 360 controller through ViGEmBus, so keyboard and mouse players can use the controller ultimate time-stop. It only acts while `StarRail.exe` is the foreground process. Licensed under GPL-3.0.
