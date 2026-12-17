using System;
using System.Reflection;

namespace FluentRDP.Services;

/// <summary>
/// Basic product metadata shown in the connection picker and About dialog.
/// The user-facing version stays at major.minor.build (e.g. 1.1.1); the fourth
/// part of the assembly version is an internal build number used only by the
/// MSI installer to generate a fresh ProductCode for in-place upgrades.
/// </summary>
internal static class AppInfo
{
    private static readonly Version AssemblyVersion =
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);

    /// <summary>User-facing version, e.g. 1.1.1.</summary>
    public static string Version => $"{AssemblyVersion.Major}.{AssemblyVersion.Minor}.{AssemblyVersion.Build}";
}
