# RDPocket

支持窗口实时调整分辨率的 RDP 客户端，内置本地加密连接保险库与每台机器独立的窗口记忆。双击已保存的机器即可免密连接。

> **Notice / 修改声明**
>
> This project is a fork of **[FluentRDP](https://github.com/fschick/FluentRDP)** by **Florian Schick**, licensed under **GPL-3.0**. The fork was branched from **FluentRDP v1.2.1**.
> It has been modified by **RDPocket contributors** in 2026: added a local DPAPI-encrypted connection vault (alias, host, port, account, password), a card-based startup picker with double-click auto-fill, per-machine window size/position memory, and removal of the forced maximize on connect.
> The original copyright notice and the `LICENSE` file are preserved unchanged. This fork is distributed under the same GPL-3.0 license.
>
> 本项目基于 Florian Schick 的 FluentRDP（GPL-3.0）修改而来，**分支起点为 FluentRDP v1.2.1**；2026 年由 RDPocket contributors 新增本地加密保险库、别名/端口保存、启动面板卡片与双击免密连接、每台机器独立窗口记忆等功能。原版权声明与 LICENSE 文件保持不变，本分支同样遵循 GPL-3.0。

## 与 FluentRDP 的差异

- **本地连接保险库** — `%AppData%\RDPocket\connections.json` 集中保存别名、主机地址（含端口）、账号、域、窗口状态以及**经 DPAPI 加密的密码**。只有当前 Windows 账户能解密，不再依赖 Windows 凭据管理器。
- **启动面板** — 所有已保存的机器以卡片形式展示，并随窗口大小自动重排。双击即可用已保存的凭据直接连接。
- **每台机器独立窗口记忆** — 每台机器各自记住自己的窗口大小和位置，启动面板也单独记忆；连接时不再强制最大化。
- **端口支持** — 所有位置均支持 `host:port` 与 `[IPv6]:port` 格式，包括凭据保险库。
- **一次性迁移** — 早期基于 FluentRDP 的版本生成的设置会在首次启动时自动迁移。
- **不再生成 `.rdp` 文件** — 设置窗口把所有信息写入保险库，新增的「保存密码」复选框决定是否保存密码；其他设置始终保存。
- **中文界面** — 设置窗口和连接面板已全面简体中文。

## 继承自 FluentRDP 的功能

- **动态窗口调整** — 窗口大小变化时自动调整远程桌面分辨率。
- **按 DPI 缩放** — 通过 DPI 缩放调节缩放级别，获得更好的可读性。
- **RDP 文件支持** — 从标准 `.rdp` 文件加载和保存连接设置。
- **命令行界面** — 功能完整的 CLI，便于自动化和脚本调用。
- **现代界面** — 简洁的 Windows 界面，支持高 DPI。

## 安装

### 系统要求

- Windows 11（已实际使用验证）
- Windows 10（已在 21H2 / Build 19044 上实际使用验证）
- MSI **Full** 版本内置 .NET 运行时；否则需要 .NET 10.0
- Microsoft RDP ActiveX 控件（MSTSCLib）—— Windows 自带

### 下载安装包

从 [Releases](https://github.com/yanziyuan/RDPocket/releases) 页面下载：

- **`RDPocket-X.X.X-FullSetup.msi`** — 内置 .NET 运行时的完整安装包
- **`RDPocket-X.X.X-Setup.msi`** — 标准安装包（需要 .NET 10.0）

## 使用

运行 `RDPocket.exe --help` 查看全部命令行选项，或直接双击 `RDPocket.exe` 打开连接面板。

已保存的连接位于 `%AppData%\RDPocket\`。`connections.json` 中的密码字段使用 Windows DPAPI 加密——将该文件复制到其他 Windows 账户或机器上，密码将无法解密。

## 从源码构建

需要：.NET 10.0 SDK、Windows、PowerShell。

```powershell
git clone https://github.com/yanziyuan/RDPocket.git
cd RDPocket
Build/scripts/fluentrdp.build.ps1
```

生成 MSI：

```powershell
Build/scripts/fluentrdp.publish.msi.ps1 -version 1.0.0 -runtime win-x64 -publishFolder out-msi
```

The build scripts keep their original `fluentrdp.*` filenames for compatibility with the upstream project layout.

## 许可证

GPL-3.0，详见 [LICENSE](LICENSE)。

## Acknowledgments

RDPocket uses the Microsoft RDP ActiveX Control (MSTSCLib) for RDP connectivity and is based on the original work of Florian Schick.
