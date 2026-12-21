崩铁时停 v1.0.1 新增系统托盘和可选的开机自启动，支持虚拟手柄断线后自动重连。默认按键保持不变，按住鼠标侧键 `X2` 进入终结技选择，再按 `1` 至 `4` 选择角色。

## 下载

| 文件 | 适用场景 |
| --- | --- |
| [安装版](https://github.com/Dq8515/StarRailTimeStop/releases/download/v1.0.1/StarRailTimeStop-v1.0.1-Setup.exe) | 首次安装或升级已有安装版，包含快捷方式和卸载器。 |
| [便携版](https://github.com/Dq8515/StarRailTimeStop/releases/download/v1.0.1/StarRailTimeStop-v1.0.1-Portable.zip) | 解压后运行 `StarRailTimeStop.exe`。 |
| [SHA-256 校验文件](https://github.com/Dq8515/StarRailTimeStop/releases/download/v1.0.1/SHA256SUMS.txt) | 核对安装版和便携版的下载文件。 |

需要 Windows 10 或 11 x64、.NET Framework 4.8 和 ViGEmBus 驱动。两个版本都附带 ViGEmBus 1.22 安装程序。发行包没有代码签名，Windows 可能提示未知发布者。

## 本次更新

- **系统托盘**　登录后隐藏运行时，右下角通知区域也会显示小黑塔图标。双击打开主窗口，右键可以隐藏窗口或退出程序。若任务栏上看不到图标，请展开「显示隐藏的图标」。
- **开机自启动**　默认关闭。勾选后，程序会创建 Windows 登录计划任务。再次启动会打开已有窗口。点击窗口关闭按钮会退出程序，想继续后台运行请使用托盘菜单中的「隐藏窗口」。
- **权限与重连**　手动启动时，程序会在需要时请求管理员授权。检测到虚拟手柄断开后会立即尝试重连。若连接失败，每隔约 3 秒重试一次。恢复后请松开并重新按下映射键。
- **安装与卸载**　升级和卸载只关闭对应目录的程序。退出失败或清理启动项失败时会停止操作。卸载保留 `mapping.ini`、其他个人文件和 ViGEmBus 驱动。

## 从 v1.0.0 升级

先退出旧版。安装版请直接运行新版安装程序，选择原安装目录。便携版请将压缩包内的程序文件复制到原目录，保留原来的 `mapping.ini`。

[查看完整变更](https://github.com/Dq8515/StarRailTimeStop/compare/v1.0.0...v1.0.1)
