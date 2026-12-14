using FluentRDP.Configuration;
using FluentRDP.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FluentRDP.Services;

/// <summary>
/// Handles persistence of recent connections. Detailed RDP parameters live in
/// .rdp files; the human-facing fields (alias, host, port, account, password)
/// and the per-machine window state live in the encrypted connections vault.
/// </summary>
internal static class RecentConnectionsService
{
    private static readonly string _recentConnectionsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RDPocket",
        "Recent"
    );

    private static readonly string _legacyRecentConnectionsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FluentRDP",
        "Recent"
    );

    static RecentConnectionsService()
    {
        // Move .rdp files saved by earlier FluentRDP-based builds into the new
        // folder so the connection picker keeps its contents after the rename.
        try
        {
            if (Directory.Exists(_legacyRecentConnectionsDirectory) &&
                !Directory.Exists(_recentConnectionsDirectory))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_recentConnectionsDirectory)!);
                Directory.Move(_legacyRecentConnectionsDirectory, _recentConnectionsDirectory);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>
    /// Loads all connections, merging .rdp parameters with the vault metadata
    /// (alias/account) and the decrypted password so a double-click fills in
    /// credentials automatically.
    /// </summary>
    public static List<ConnectionSettings> LoadAll()
    {
        var vaultRecords = ConnectionsStoreService.LoadAll();

        var rdpConnections = new List<ConnectionSettings>();
        if (Directory.Exists(_recentConnectionsDirectory))
        {
            var rdpFiles = Directory.GetFiles(_recentConnectionsDirectory, "*.rdp", SearchOption.TopDirectoryOnly);
            rdpConnections = rdpFiles
                .Select(RdpFileService.ReadFromFile)
                .Where(setting => setting.Hostname.IsValidHostname())
                .ToList();
        }

        // Connections that exist only in the vault (never saved to an .rdp yet).
        var vaultOnly = vaultRecords
            .Where(r => !string.IsNullOrWhiteSpace(r.Hostname))
            .Where(r => !rdpConnections.Any(s => string.Equals(s.Hostname, r.Hostname, StringComparison.OrdinalIgnoreCase)))
            .Select(r =>
            {
                var settings = ConnectionSettings.Default.Clone();
                settings.Hostname = r.Hostname;
                settings.LastConnected = r.LastConnected;
                return settings;
            });

        var all = rdpConnections.Concat(vaultOnly);

        foreach (var settings in all)
        {
            var record = ConnectionsStoreService.Find(settings.Hostname, vaultRecords);
            if (record == null)
                continue;

            // Vault is the authority for these fields when present; keep the
            // .rdp value as a fallback for machines edited before the vault existed.
            if (!string.IsNullOrWhiteSpace(record.Alias))
                settings.Alias = record.Alias;
            if (!string.IsNullOrWhiteSpace(record.Username))
                settings.Username = record.Username;
            if (record.Domain != null)
                settings.Domain = record.Domain;
            settings.LastConnected = record.LastConnected;

            if (!string.IsNullOrWhiteSpace(record.EncryptedPassword))
                settings.Password = ConnectionsStoreService.Decrypt(record.EncryptedPassword);
        }

        return all
            .DistinctBy(setting => setting.Hostname, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Adds or updates a connection. RDP parameters are written to the .rdp file
    /// and the human-facing metadata is mirrored into the encrypted vault.
    /// </summary>
    public static void AddOrUpdate(ConnectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(settings.Hostname))
            throw new ArgumentException("Hostname cannot be null or empty.", nameof(settings));

        settings.LastConnected = DateTime.Now;

        var filePath = GetRdpFilePath(settings.Hostname);
        RdpFileService.SaveToFile(settings, filePath);

        ConnectionsStoreService.Upsert(settings.Hostname, record =>
        {
            record.Alias = settings.Alias;
            record.Username = settings.Username;
            record.Domain = settings.Domain;
            record.LastConnected = settings.LastConnected;
            if (!string.IsNullOrWhiteSpace(settings.Password))
                record.EncryptedPassword = ConnectionsStoreService.Encrypt(settings.Password);
        });
    }

    /// <summary>
    /// Removes a connection from both the .rdp folder and the vault.
    /// </summary>
    public static bool Remove(string? hostname)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            throw new ArgumentException("Hostname cannot be null or empty.", nameof(hostname));

        var filePath = GetRdpFilePath(hostname);
        var rdpDeleted = false;

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            rdpDeleted = true;
        }

        ConnectionsStoreService.Remove(hostname);
        return rdpDeleted;
    }

    /// <summary>
    /// Gets the file path for a connection based on its hostname.
    /// </summary>
    private static string GetRdpFilePath(string hostname)
    {
        var sanitizedHostname = SanitizeHostnameForFilename(hostname);
        var fileName = $"{sanitizedHostname}.rdp";
        return Path.Combine(_recentConnectionsDirectory, fileName);
    }

    /// <summary>
    /// Sanitizes a hostname to be safe for use as a filename.
    /// </summary>
    private static string SanitizeHostnameForFilename(string hostname)
    {
        var sanitizedPath = Path.GetInvalidFileNameChars()
            .Concat([':', '[', ']']) // Port separator, IPv6 brackets
            .Aggregate(
                hostname,
                (current, invalidChar) => current.Replace(invalidChar, '_')
            );

        return sanitizedPath;
    }
}
