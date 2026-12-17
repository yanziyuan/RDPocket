using FluentRDP.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace FluentRDP.Services;

/// <summary>
/// Single local vault for every saved connection: alias, host (including port),
/// account, DPAPI-encrypted password and the per-machine window state.
/// Everything lives in the application data directory: RDPocketData next to
/// the executable in portable builds, %AppData%\RDPocket in installed builds.
/// Passwords never depend on the Windows Credential Manager (whose
/// DomainPassword blobs cannot be read back on Windows 10/11).
/// </summary>
internal static class ConnectionsStoreService
{
    private static readonly string VaultDirectory = AppPaths.DataDirectory;

    private static readonly string VaultFile = Path.Combine(VaultDirectory, "connections.json");

    private static readonly string? LegacyVaultFile = AppPaths.IsPortable
        ? null
        : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FluentRDP",
            "connections.json");

    static ConnectionsStoreService()
    {
        // One-time migration from the old FluentRDP-named folder. The encryption
        // entropy below is deliberately left unchanged so DPAPI-protected
        // passwords remain readable after the rename.
        try
        {
            if (LegacyVaultFile != null && !File.Exists(VaultFile) && File.Exists(LegacyVaultFile))
            {
                Directory.CreateDirectory(VaultDirectory);
                File.Copy(LegacyVaultFile, VaultFile, overwrite: false);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // Fixed entropy keeps decryption stable across builds and across the rename.
    // DPAPI with CurrentUser scope means only this Windows account can decrypt.
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("FluentRDP.ConnectionVault.v1");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    internal sealed class Record
    {
        public string Hostname { get; set; } = string.Empty;
        public string? Alias { get; set; }
        public string? Username { get; set; }
        public string? Domain { get; set; }
        public string? EncryptedPassword { get; set; }
        public DateTime LastConnected { get; set; }
        public WindowSettings? Window { get; set; }

        /// <summary>
        /// Full set of RDP parameters stored as name/value pairs, so no
        /// separate .rdp files are needed any more.
        /// </summary>
        public Dictionary<string, string>? Settings { get; set; }
    }

    /// <summary>
    /// Loads every record from the vault. Returns an empty list when the file is
    /// missing or unreadable so a corrupt vault never blocks the application.
    /// </summary>
    public static List<Record> LoadAll()
    {
        if (!File.Exists(VaultFile))
            return [];

        try
        {
            var json = File.ReadAllText(VaultFile);
            return JsonSerializer.Deserialize<List<Record>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static void SaveAll(List<Record> records)
    {
        Directory.CreateDirectory(VaultDirectory);
        var json = JsonSerializer.Serialize(records, JsonOptions);

        // Write to a temporary file then replace, so an interrupted write cannot
        // leave a half-written vault behind.
        var temporaryFile = VaultFile + ".tmp";
        File.WriteAllText(temporaryFile, json);
        File.Move(temporaryFile, VaultFile, overwrite: true);
    }

    /// <summary>
    /// Finds a record by hostname, matching either the exact full address or the
    /// canonical host (port stripped) for compatibility with older entries.
    /// </summary>
    public static Record? Find(string? hostname, List<Record>? source = null)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            return null;

        var records = source ?? LoadAll();
        var trimmed = hostname.Trim();

        var exact = records.FirstOrDefault(
            r => string.Equals(r.Hostname, trimmed, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
            return exact;

        var canonical = Canonical(trimmed);
        return records.FirstOrDefault(
            r => string.Equals(Canonical(r.Hostname), canonical, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Creates or updates the record for a hostname and applies the mutation.
    /// </summary>
    public static Record Upsert(string hostname, Action<Record> mutate)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            throw new ArgumentException("Hostname cannot be null or empty.", nameof(hostname));

        var records = LoadAll();
        var record = Find(hostname, records);
        if (record == null)
        {
            record = new Record { Hostname = hostname.Trim() };
            records.Add(record);
        }

        mutate(record);
        SaveAll(records);
        return record;
    }

    /// <summary>
    /// Removes the whole record for a hostname.
    /// </summary>
    public static void Remove(string? hostname)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            return;

        var records = LoadAll();
        var record = Find(hostname, records);
        if (record == null)
            return;

        records.Remove(record);
        SaveAll(records);
    }

    public static string? Encrypt(string? password)
    {
        if (password == null)
            return null;

        var bytes = Encoding.UTF8.GetBytes(password);
        var protectedBytes = ProtectedData.Protect(bytes, Entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    public static string? Decrypt(string? encrypted)
    {
        if (string.IsNullOrWhiteSpace(encrypted))
            return null;

        try
        {
            var bytes = Convert.FromBase64String(encrypted);
            var plain = ProtectedData.Unprotect(bytes, Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch (CryptographicException)
        {
            // Vault was written by another Windows account/machine - unreadable here.
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Loads the window state for a hostname. An empty/null hostname is the
    /// startup picker's own window and is stored under an empty key.
    /// </summary>
    public static WindowSettings? LoadWindow(string? hostname)
    {
        var key = hostname ?? string.Empty;
        return LoadAll().FirstOrDefault(
            r => string.Equals(r.Hostname, key, StringComparison.OrdinalIgnoreCase))?.Window;
    }

    /// <summary>
    /// Saves the window state for a hostname (empty key for the startup picker).
    /// </summary>
    public static void SaveWindow(string? hostname, WindowSettings window)
    {
        var key = hostname ?? string.Empty;
        var records = LoadAll();
        var record = records.FirstOrDefault(
            r => string.Equals(r.Hostname, key, StringComparison.OrdinalIgnoreCase));

        if (record == null)
        {
            record = new Record { Hostname = key };
            records.Add(record);
        }

        record.Window = window;
        SaveAll(records);
    }

    /// <summary>
    /// Strips an optional ":port" suffix and IPv6 brackets so that
    /// "host:3390", "10.0.0.30:3390" and "[2001:db8::1]:3389" map to the
    /// plain host used for compatibility matching.
    /// </summary>
    private static string Canonical(string hostname)
    {
        var host = hostname.Trim();

        if (host.StartsWith('['))
        {
            var close = host.IndexOf(']');
            return close > 0 ? host[..(close + 1)] : host;
        }

        var firstColon = host.IndexOf(':');
        if (firstColon > 0 && firstColon == host.LastIndexOf(':'))
            return host[..firstColon];

        return host;
    }
}
