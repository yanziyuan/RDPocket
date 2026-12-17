using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace FluentRDP.Services;

internal enum AppLanguage
{
    Chinese,
    English
}

/// <summary>
/// Application language preference. Stored separately from the connection
/// vault so switching language never touches saved credentials.
/// </summary>
internal static class LocalizationService
{
    private static readonly string PreferencesDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RDPocket");

    private static readonly string PreferencesFile = Path.Combine(PreferencesDirectory, "preferences.json");

    private sealed class Preferences
    {
        public string Language { get; set; } = "zh";
    }

    static LocalizationService()
    {
        try
        {
            if (File.Exists(PreferencesFile))
            {
                var saved = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PreferencesFile));
                if (saved?.Language == "en")
                    Current = AppLanguage.English;
            }
        }
        catch (JsonException) { }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static AppLanguage Current { get; private set; } = AppLanguage.Chinese;

    public static bool IsEnglish => Current == AppLanguage.English;

    public static event EventHandler? LanguageChanged;

    public static void SetLanguage(AppLanguage language)
    {
        if (Current == language)
            return;

        Current = language;
        try
        {
            Directory.CreateDirectory(PreferencesDirectory);
            File.WriteAllText(PreferencesFile, JsonSerializer.Serialize(new Preferences
            {
                Language = language == AppLanguage.English ? "en" : "zh"
            }));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }
}

/// <summary>
/// All user-visible strings for the connection picker, settings dialog,
/// validation messages and connection cards.
/// </summary>
internal static class L
{
    private static string T(string zh, string en)
        => LocalizationService.IsEnglish ? en : zh;

    private static bool En => LocalizationService.IsEnglish;

    // Picker
    public static string Connect => T("连接", "Connect");
    public static string New => T("新建", "New");
    public static string Settings => T("设置", "Settings");
    public static string Cancel => T("取消", "Cancel");
    public static string Connecting => T("正在连接...", "Connecting...");
    public static string ConnectingTo(string? host)
        => En ? $"Connecting to {host ?? string.Empty}..." : $"正在连接 {host ?? string.Empty}...";
    public static string RemoteDesktopClient => T("远程桌面客户端", "Remote Desktop Client");
    public static string NoConnections => En
        ? "No saved connections yet.\nClick \"Settings\" to add a remote machine, then connect here."
        : "还没有保存的连接。\n请点“设置”添加远程机器，然后在这里连接。";

    // Settings dialog
    public static string Language => T("语言：", "Language:");
    public static string WindowsKey => T("Windows 键：", "Windows key:");
    public static string AudioInput => T("音频输入：", "Audio input:");
    public static string Playback => T("播放：", "Playback:");
    public static string LocalDrives => T("本地驱动器：", "Local drives:");
    public static string ServerAuthentication => T("服务器身份验证", "Server authentication");
    public static string InvalidCertificate => T("证书无效时：", "Invalid certificate:");
    public static string Redirection => T("重定向", "Redirection");
    public static string RedirectSmartCards => T("重定向智能卡", "Redirect smart cards");
    public static string RedirectPrinters => T("重定向打印机", "Redirect printers");
    public static string RedirectClipboard => T("重定向剪贴板", "Redirect clipboard");
    public static string Display => T("显示", "Display");
    public static string ScreenScaling => T("屏幕缩放：", "Screen scaling:");
    public static string BitmapPersistence => T("启用位图缓存", "Enable bitmap caching");
    public static string Compression => T("启用压缩", "Enable compression");
    public static string ScreenMode => T("屏幕模式：", "Screen mode:");
    public static string AutoResize => T("自动调整大小", "Auto-resize");
    public static string SmartSizing => T("智能缩放", "Smart sizing");
    public static string DpiScale => T("DPI 缩放比例：", "DPI scale:");
    public static string ColorDepth => T("颜色深度：", "Color depth:");
    public static string WidthHeight => T("宽度 / 高度：", "Width / height:");
    public static string ConnectionGroup => T("连接", "Connection");
    public static string Alias => T("别名：", "Alias:");
    public static string Password => T("密码：", "Password:");
    public static string SavePassword => T("保存密码", "Save password");
    public static string CredSsp => T("CredSSP / 网络级别身份验证", "CredSSP / Network Level Authentication");
    public static string Username => T("用户名：", "Username:");
    public static string HostAddress => T("主机地址：", "Host address:");
    public static string Save => T("保存", "Save");
    public static string Experience => T("体验", "Experience");
    public static string PinConnectionBar => T("固定连接栏", "Pin connection bar");
    public static string ShowConnectionBar => T("显示连接栏", "Show connection bar");
    public static string BadgeColor => T("图标角标颜色：", "Icon badge color:");
    public static string SettingsTitle(string? alias) => string.IsNullOrWhiteSpace(alias)
        ? T("设置 - RDPocket", "Settings - RDPocket")
        : (En ? $"Settings ({alias}) - RDPocket" : $"设置（{alias}）- RDPocket");
    public static string InvalidSettingsTitle => T("连接设置无效", "Invalid connection settings");
    public static string InvalidSettingsBody(IEnumerable<string> errors)
    {
        var list = string.Join(Environment.NewLine, errors.Select(error => $"- {error}"));
        return En
            ? $"The connection settings are invalid:{Environment.NewLine}{Environment.NewLine}{list}"
            : $"连接设置无效，原因如下：{Environment.NewLine}{Environment.NewLine}{list}";
    }

    // Combo options
    public static string KeyboardLocal => T("本地计算机", "On local computer");
    public static string KeyboardRemote => T("远程计算机", "On remote computer");
    public static string KeyboardFullScreen => T("仅全屏时", "In full screen only");
    public static string AudioLocal => T("在本地播放", "Play on local computer");
    public static string AudioRemote => T("在远程播放", "Play on remote computer");
    public static string AudioNone => T("不播放", "Do not play");
    public static string CaptureNone => T("不录制", "Do not record");
    public static string CaptureLocal => T("从本机录制", "Record from local computer");
    public static string Windowed => T("窗口", "Windowed");
    public static string FullScreen => T("全屏", "Full screen");
    public static string AllMonitors => T("使用所有显示器", "Use all monitors");
    public static string SameAsHost => T("与主机相同", "Same as host");
    public static string HighColor15 => T("增强色（15 位）", "High color (15 bit)");
    public static string HighColor16 => T("增强色（16 位）", "High color (16 bit)");
    public static string TrueColor24 => T("真彩色（24 位）", "True color (24 bit)");
    public static string Highest32 => T("最高质量（32 位）", "Highest quality (32 bit)");
    public static string AuthConnect => T("连接时不警告", "Connect without warning");
    public static string AuthDoNotConnect => T("不连接", "Do not connect");
    public static string AuthWarn => T("警告用户", "Warn user");
    public static string AuthNoRequirement => T("无要求", "No requirement");

    // Validation
    public static string WidthPositive => T("宽度必须大于 0。", "Width must be greater than 0.");
    public static string HeightPositive => T("高度必须大于 0。", "Height must be greater than 0.");
    public static string ColorDepthValid => T("颜色深度必须是 8、15、16、24 或 32。", "Color depth must be 8, 15, 16, 24 or 32.");
    public static string ScaleRange => T("缩放比例必须在 100 到 500 之间。", "Scale factor must be between 100 and 500.");
    public static string HostRequired => T("必须填写有效的主机地址。", "A valid host address is required.");

    // Cards
    public static string DefaultPort => T("RDP · 默认端口", "RDP · default port");
    public static string Port(int port) => En ? $"RDP · port {port}" : $"RDP · 端口 {port}";

    // Version and About
    public static string VersionLabel(string version) => En ? $"v{version}" : $"版本 {version}";
    public static string About => T("关于", "About");
    public static string AboutTitle => T("关于 RDPocket", "About RDPocket");
    public static string AboutBody(string version) => En
        ? $"RDPocket {version}\n\n" +
          "A windowed RDP client with live resolution changes, a local encrypted\n" +
          "connection vault and per-machine window memory.\n\n" +
          "Fork of FluentRDP v1.2.1 by Florian Schick (GPL-3.0).\n" +
          "License: GPL-3.0"
        : $"RDPocket {version}\n\n" +
          "支持窗口实时调整分辨率的 RDP 客户端，内置本地加密连接保险库，\n" +
          "并为每台机器分别记住窗口大小和位置。\n\n" +
          "基于 Florian Schick 的 FluentRDP v1.2.1（GPL-3.0）修改。\n" +
          "许可证：GPL-3.0";

    public static string ProjectLabel => T("项目地址：", "Project: ");
    public static string FeedbackLabel => T("问题反馈：", "Feedback: ");
    public static string OpenLinkFailed => T("无法打开链接，请手动复制地址。", "Could not open the link. Please copy the address manually.");
    public static string OpenLinkFailedTitle => T("打开失败", "Open link failed");

    public static string Alipay => T("支付宝", "Alipay");
    public static string WeChatPay => T("微信支付", "WeChat Pay");
    public static string SponsorTitle => T("赞助与支持", "Support this project");
    public static string Close => T("关闭", "Close");
    public static string SponsorText => En
        ? "RDPocket is free and open source. Maintenance and updates take time.\n" +
          "If it has been useful to you, feel free to scan the QR codes below and buy me a\n" +
          "coffee — any amount is appreciated. Bug reports and suggestions are just as\n" +
          "valuable. Thank you!  — yanziyuan"
        : "RDPocket 是免费开源软件，维护和更新需要时间与精力。如果它确实帮到了你，\n" +
          "欢迎扫描下方二维码请我喝杯咖啡；金额随意，你的支持会让我更有动力继续完善。\n" +
          "问题反馈和建议同样十分宝贵。谢谢你！  —— yanziyuan";
}
