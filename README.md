# RDPocket

支持窗口实时调整分辨率的 RDP 客户端，带本地加密连接保险库。界面支持中文 / English 切换。

> **Notice / 修改声明**
>
> This project is a fork of **[FluentRDP](https://github.com/fschick/FluentRDP)** by **Florian Schick**, licensed under **GPL-3.0**. The fork was branched from **FluentRDP v1.2.1**.
> It has been modified by **RDPocket contributors** in 2026: added a local DPAPI-encrypted connection vault (alias, host, port, account, password), a card-based startup picker with double-click auto-fill, per-machine window size/position memory, and removal of the forced maximize on connect.
> The original copyright notice and the `LICENSE` file are preserved unchanged. This fork is distributed under the same GPL-3.0 license.
>
> 本项目基于 Florian Schick 的 FluentRDP（GPL-3.0）修改而来，**分支起点为 FluentRDP v1.2.1**；2026 年由 RDPocket contributors 新增本地加密保险库、别名/端口保存、启动面板卡片与双击免密连接、每台机器独立窗口记忆等功能。原版权声明与 LICENSE 文件保持不变，本分支同样遵循 GPL-3.0。

## 中文

**功能**：窗口大小变化时自动调整远程分辨率；启动面板以卡片展示已保存的机器，双击即可连接；支持别名、`host:port` 与 `[IPv6]:port`；账号与经 DPAPI 加密的密码保存在本机；每台机器各自记住窗口大小和位置；连接面板每次打开在当前显示器居中；中英文界面可在「设置」中切换。

**下载**：从 [Releases](https://github.com/yanziyuan/RDPocket/releases) 获取 `RDPocket-X.X.X-FullSetup.msi`（内置 .NET 运行时）、`RDPocket-X.X.X-Setup.msi`（需 .NET 10.0）或 `RDPocket-X.X.X-Portable.zip`（绿色免安装，内置运行时）。

**使用**：双击 `RDPocket.exe` 打开连接面板；点「设置」或「新建」填写连接信息，用「保存」存入本地保险库，用「连接」临时连接而不保存。密码由 Windows DPAPI 按当前账户加密；安装版保存在 `%AppData%\RDPocket`，绿色版所有数据保存在解压目录的 `RDPocketData` 文件夹（请勿删除 `portable.txt`）。换 Windows 账户后密码需重新输入。完整命令行参数见 `RDPocket.exe --help`。

**系统要求**：Windows 10 21H2（Build 19044）/ Windows 11；MSI Full 版与绿色版无需另装运行时。

**构建**：需要 .NET 10 SDK 与 PowerShell，使用 `Build/scripts/fluentrdp.publish.msi.ps1` 生成 Full 与标准版 MSI，使用 `Build/scripts/fluentrdp.publish.portable.ps1` 生成绿色 zip。

**许可证**：GPL-3.0，详见 [LICENSE](LICENSE)。

**赞助 / 支持**：RDPocket 是免费开源软件，维护和更新需要时间与精力。如果它确实帮到了你，欢迎扫描下面的二维码请我喝杯咖啡；金额随意，你的支持会让我更有动力继续完善。问题反馈：[yanziyuanchn@foxmail.com](mailto:yanziyuanchn@foxmail.com)。谢谢你！—— yanziyuan

| 支付宝 | 微信支付 |
| :---: | :---: |
| <img src="FluentRDP/Assets/Sponsor/alipay-qr.png" width="180" alt="支付宝赞助码"> | <img src="FluentRDP/Assets/Sponsor/wechat-qr.png" width="180" alt="微信赞助码"> |

## English

**Features**: live remote resolution changes when the window is resized; a card-based startup picker where double-click connects instantly; aliases plus `host:port` and `[IPv6]:port` support; accounts and DPAPI-encrypted passwords stored locally; per-machine window size and position memory; the picker opens centered on the current monitor; Chinese / English UI switch in Settings.

**Download**: grab `RDPocket-X.X.X-FullSetup.msi` (bundled .NET runtime), `RDPocket-X.X.X-Setup.msi` (needs .NET 10.0) or `RDPocket-X.X.X-Portable.zip` (portable, bundled runtime) from [Releases](https://github.com/yanziyuan/RDPocket/releases).

**Usage**: double-click `RDPocket.exe` to open the picker; use Settings / New to enter connection details. Save writes to the local vault, while Connect makes a one-off connection without saving. Passwords are encrypted with Windows DPAPI for the current account: installed builds use `%AppData%\RDPocket`, while portable builds keep all generated data in `RDPocketData` next to the executable (keep `portable.txt`). Passwords must be re-entered under another Windows account. Run `RDPocket.exe --help` for all CLI options.

**Requirements**: Windows 10 21H2 (Build 19044) / Windows 11; the Full MSI and portable zip need no separate runtime.

**Build**: .NET 10 SDK and PowerShell required; run `Build/scripts/fluentrdp.publish.msi.ps1` for the Full and standard MSI packages, or `Build/scripts/fluentrdp.publish.portable.ps1` for the portable zip.

**License**: GPL-3.0, see [LICENSE](LICENSE).

**Support**: RDPocket is free and open source. Maintenance and updates take time. If it has been useful to you, feel free to scan the QR codes below and buy me a coffee — any amount is appreciated. Bug reports and suggestions: [yanziyuanchn@foxmail.com](mailto:yanziyuanchn@foxmail.com). Thank you! — yanziyuan

| Alipay | WeChat Pay |
| :---: | :---: |
| <img src="FluentRDP/Assets/Sponsor/alipay-qr.png" width="180" alt="Alipay sponsor QR code"> | <img src="FluentRDP/Assets/Sponsor/wechat-qr.png" width="180" alt="WeChat Pay sponsor QR code"> |

Detailed change history is recorded in commit messages and GitHub Releases, not in this README.
