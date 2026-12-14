using FluentRDP.Configuration;
using System;
using System.Windows.Forms;

namespace FluentRDP.Services;

/// <summary>
/// Persists per-machine window settings in the shared connections vault.
/// Each hostname keeps its own size/position/maximized state; the startup
/// picker uses an empty key.
/// </summary>
internal static class WindowPersistenceService
{
    /// <summary>
    /// Loads window settings for a hostname from the vault.
    /// </summary>
    public static WindowSettings? Load(string? hostname)
        => ConnectionsStoreService.LoadWindow(hostname);

    /// <summary>
    /// Saves window settings for a hostname into the vault.
    /// </summary>
    public static void Save(this WindowSettings settings, string? hostname)
        => ConnectionsStoreService.SaveWindow(hostname, settings);

    public static void ApplyWindowSettings(this Form window, WindowSettings windowSettings)
    {
        var hasPosition = windowSettings.WindowX.HasValue && windowSettings.WindowY.HasValue;
        var hasSize = windowSettings.WindowWidth.HasValue || windowSettings.WindowHeight.HasValue;

        if (hasPosition || hasSize)
        {
            window.StartPosition = FormStartPosition.Manual;

            if (windowSettings.WindowX.HasValue)
                window.Left = windowSettings.WindowX.Value;

            if (windowSettings.WindowY.HasValue)
                window.Top = windowSettings.WindowY.Value;

            if (windowSettings.WindowWidth.HasValue)
                window.Width = windowSettings.WindowWidth.Value;

            if (windowSettings.WindowHeight.HasValue)
                window.Height = windowSettings.WindowHeight.Value;
        }

        if (windowSettings.Maximized == true)
            window.WindowState = FormWindowState.Maximized;
    }

    public static WindowSettings GetWindowSettings(this Form window)
    {
        var windowSettings = new WindowSettings
        {
            WindowX = window.WindowState == FormWindowState.Normal ? window.Left : window.RestoreBounds.Left,
            WindowY = window.WindowState == FormWindowState.Normal ? window.Top : window.RestoreBounds.Top,
            WindowWidth = window.WindowState == FormWindowState.Normal ? window.Width : window.RestoreBounds.Width,
            WindowHeight = window.WindowState == FormWindowState.Normal ? window.Height : window.RestoreBounds.Height,
            Maximized = window.WindowState == FormWindowState.Maximized,
        };

        return windowSettings;
    }
}
