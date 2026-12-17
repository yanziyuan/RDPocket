using FluentRDP.Configuration;
using FluentRDP.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FluentRDP.Services;

/// <summary>
/// Handles persistence of saved connections. Everything (all RDP parameters,
/// alias, account, password and per-machine window state) lives in the single
/// encrypted connections vault. No .rdp files are written any more; existing
/// ones are imported once for a smooth upgrade.
/// </summary>
internal static class RecentConnectionsService
{
    private static readonly string _recentConnectionsDirectory = Path.Combine(
        AppPaths.DataDirectory,
        "Recent"
    );

    private static readonly string _legacyFluentRdpDirectory = AppPaths.IsPortable
        ? Path.Combine(AppPaths.DataDirectory, "Recent")
        : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FluentRDP",
            "Recent"
        );

    /// <summary>
    /// Loads every connection from the vault, restoring the full parameter set.
    /// Passwords are decrypted here so a double-click fills in credentials.
    /// </summary>
    public static List<ConnectionSettings> LoadAll()
    {
        ImportLegacyRdpFilesOnce();

        var vaultRecords = ConnectionsStoreService.LoadAll();

        var connections = vaultRecords
            .Where(r => !string.IsNullOrWhiteSpace(r.Hostname))
            .Select(record =>
            {
                var settings = ConnectionSettings.Default.Clone();
                RdpFileService.ApplySettingsDictionary(settings, record.Settings);
                settings.Hostname = record.Hostname;
                settings.LastConnected = record.LastConnected;

                if (!string.IsNullOrWhiteSpace(record.Alias))
                    settings.Alias = record.Alias;
                if (!string.IsNullOrWhiteSpace(record.Username))
                    settings.Username = record.Username;
                if (record.Domain != null)
                    settings.Domain = record.Domain;
                if (!string.IsNullOrWhiteSpace(record.EncryptedPassword))
                    settings.Password = ConnectionsStoreService.Decrypt(record.EncryptedPassword);

                return settings;
            })
            .Where(s => s.Hostname.IsValidHostname())
            .DistinctBy(s => s.Hostname, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(s => s.LastConnected)
            .ToList();

        return connections;
    }

    /// <summary>
    /// Adds or updates a connection in the vault.
    /// When savePassword is false, any previously stored password is removed
    /// and the supplied one is not persisted; other settings are always saved.
    /// </summary>
    public static void AddOrUpdate(ConnectionSettings settings, bool savePassword = true)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(settings.Hostname))
            throw new ArgumentException("Hostname cannot be null or empty.", nameof(settings));

        settings.LastConnected = DateTime.Now;
        var parameters = RdpFileService.ToSettingsDictionary(settings);

        ConnectionsStoreService.Upsert(settings.Hostname, record =>
        {
            record.Settings = parameters;
            record.Alias = settings.Alias;
            record.Username = settings.Username;
            record.Domain = settings.Domain;
            record.LastConnected = settings.LastConnected;
            record.EncryptedPassword = savePassword && !string.IsNullOrWhiteSpace(settings.Password)
                ? ConnectionsStoreService.Encrypt(settings.Password)
                : null;
        });
    }

    /// <summary>
    /// Returns whether a readable password has been saved for a host.
    /// </summary>
    public static bool HasSavedPassword(string? hostname)
    {
        var record = ConnectionsStoreService.Find(hostname);
        return record != null && !string.IsNullOrWhiteSpace(record.EncryptedPassword);
    }

    /// <summary>
    /// Removes a connection from the vault (and any legacy .rdp file).
    /// </summary>
    public static bool Remove(string? hostname)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            throw new ArgumentException("Hostname cannot be null or empty.", nameof(hostname));

        var legacyFile = GetLegacyRdpFilePath(hostname);
        if (File.Exists(legacyFile))
        {
            try { File.Delete(legacyFile); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        ConnectionsStoreService.Remove(hostname);
        return true;
    }

    /// <summary>
    /// Imports parameters from the .rdp files written by earlier builds into
    /// the vault exactly once, then stops using files entirely.
    /// </summary>
    private static void ImportLegacyRdpFilesOnce()
    {
        foreach (var directory in new[] { _recentConnectionsDirectory, _legacyFluentRdpDirectory })
        {
            if (!Directory.Exists(directory))
                continue;

            string[] rdpFiles;
            try
            {
                rdpFiles = Directory.GetFiles(directory, "*.rdp", SearchOption.TopDirectoryOnly);
            }
            catch (IOException) { continue; }
            catch (UnauthorizedAccessException) { continue; }

            foreach (var file in rdpFiles)
            {
                try
                {
                    var settings = RdpFileService.ReadFromFile(file);
                    if (!settings.Hostname.IsValidHostname())
                        continue;

                    // Don't overwrite an entry that already exists in the vault.
                    if (ConnectionsStoreService.Find(settings.Hostname) != null)
                        continue;

                    ConnectionsStoreService.Upsert(settings.Hostname, record =>
                    {
                        record.Settings = RdpFileService.ToSettingsDictionary(settings);
                        record.Alias = settings.Alias;
                        record.Username = settings.Username;
                        record.Domain = settings.Domain;
                        record.LastConnected = settings.LastConnected;
                    });
                }
                catch (IOException) { }
                catch (InvalidDataException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static string GetLegacyRdpFilePath(string hostname)
    {
        var sanitizedHostname = Path.GetInvalidFileNameChars()
            .Concat([':', '[', ']'])
            .Aggregate(hostname, (current, invalidChar) => current.Replace(invalidChar, '_'));
        return Path.Combine(_recentConnectionsDirectory, $"{sanitizedHostname}.rdp");
    }
}
