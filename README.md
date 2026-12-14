# RDPocket

RDP client with live window resizing, a local encrypted connection vault, and per-machine window memory. Double-click a saved machine to connect without typing a password.

> **Notice / 修改声明**
>
> This project is a fork of **[FluentRDP](https://github.com/fschick/FluentRDP)** by **Florian Schick**, licensed under **GPL-3.0**.
> It has been modified by **RDPocket contributors** in 2026: added a local DPAPI-encrypted connection vault (alias, host, port, account, password), a card-based startup picker with double-click auto-fill, per-machine window size/position memory, and removal of the forced maximize on connect.
> The original copyright notice and the `LICENSE` file are preserved unchanged. This fork is distributed under the same GPL-3.0 license.
>
> 本项目基于 Florian Schick 的 FluentRDP（GPL-3.0）修改而来，2026 年由 RDPocket contributors 新增本地加密保险库、别名/端口保存、启动面板卡片与双击免密连接、每台机器独立窗口记忆等功能。原版权声明与 LICENSE 文件保持不变，本分支同样遵循 GPL-3.0。

## What is different from FluentRDP

- **Local connection vault** — `%AppData%\RDPocket\connections.json` stores alias, host (with port), account, domain, window state, and a **DPAPI-encrypted password**. Only the current Windows account can decrypt it; the Windows Credential Manager is no longer required.
- **Startup picker** — all saved machines are shown as cards and reflow with the window. Double-click connects immediately with saved credentials filled in.
- **Per-machine window memory** — each machine remembers its own size and position; the picker remembers its own too. No forced maximize when connecting.
- **Port support** — `host:port` and `[IPv6]:port` are accepted everywhere, including the credentials vault.
- **One-time migration** — settings created by earlier FluentRDP-based builds are migrated automatically on first launch.
- **No `.rdp` files** — the settings dialog saves everything into the vault; a new "保存密码" (Save password) checkbox controls whether the password is stored. All other settings are always saved.
- **Chinese UI** — the settings dialog and connection picker are fully localized in Simplified Chinese.

## Features inherited from FluentRDP

- **Dynamic Window Resizing**: automatically adjusts the remote desktop resolution as the window is resized
- **Zoomable (by DPI)**: adjustable zoom levels via DPI scaling for better readability
- **RDP File Support**: load and save connection settings from standard `.rdp` files
- **Command-Line Interface**: full-featured CLI for automation and scripting
- **Modern UI**: clean Windows interface with high DPI support

## Installation

### Requirements

- Windows 11 (other Windows versions may work but are untested)
- The MSI **Full** build includes the .NET runtime; otherwise .NET 10.0 is required
- Microsoft RDP ActiveX Control (MSTSCLib) — included with Windows

### Releases

Download installers from the [Releases](https://github.com/yanziyuan/RDPocket/releases) page:

- **`RDPocket-X.X.X-FullSetup.msi`** — full installer with .NET runtime included
- **`RDPocket-X.X.X-Setup.msi`** — standard installer (requires .NET 10.0)

## Usage

Run `RDPocket.exe --help` for all command-line options, or simply double-click `RDPocket.exe` to open the connection picker.

Saved connections live in `%AppData%\RDPocket\`. The password field in `connections.json` is encrypted with Windows DPAPI — copying that file to another Windows account or machine will make the passwords unreadable.

## Build from source

Requirements: .NET 10.0 SDK, Windows, PowerShell.

```powershell
git clone https://github.com/yanziyuan/RDPocket.git
cd RDPocket
Build/scripts/fluentrdp.build.ps1
```

To produce an MSI:

```powershell
Build/scripts/fluentrdp.publish.msi.ps1 -version 1.0.0 -runtime win-x64 -publishFolder out-msi
```

The build scripts keep their original `fluentrdp.*` filenames for compatibility with the upstream project layout.

## License

GPL-3.0. See [LICENSE](LICENSE).

## Acknowledgments

RDPocket uses the Microsoft RDP ActiveX Control (MSTSCLib) for RDP connectivity and is based on the original work of Florian Schick.
