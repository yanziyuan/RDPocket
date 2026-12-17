using System;
using System.IO;

namespace FluentRDP.Services;

/// <summary>
/// Central location for all user-generated data.
/// Portable builds ship with a portable.txt marker next to RDPocket.exe; when
/// present, every file (connection vault, language preference and legacy RDP
/// imports) stays inside RDPocketData under the extracted folder. Installed
/// builds keep using the usual %AppData%\RDPocket directory.
/// </summary>
internal static class AppPaths
{
    private static readonly string AppDirectory = AppContext.BaseDirectory;

    public static bool IsPortable => File.Exists(Path.Combine(AppDirectory, "portable.txt"));

    public static string DataDirectory
    {
        get
        {
            var directory = IsPortable
                ? Path.Combine(AppDirectory, "RDPocketData")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RDPocket");

            try
            {
                Directory.CreateDirectory(directory);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            return directory;
        }
    }
}
