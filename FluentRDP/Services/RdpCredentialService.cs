using FluentRDP.Platform;
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace FluentRDP.Services;

/// <summary>
/// Stores connection passwords in the local encrypted vault (the application
/// data directory, or RDPocketData in portable builds) using Windows DPAPI.
///
/// Windows protects CRED_TYPE_DOMAIN_PASSWORD blobs with LSA, so a program can
/// never read the plaintext back (CredRead returns CredentialBlobSize = 0).
/// Keeping our own DPAPI-encrypted store makes "save password" work reliably
/// on Windows 10/11 without the credential manager.
///
/// Credentials saved by earlier builds in the credential manager (Generic or
/// legacy TERMSRV DomainPassword) are migrated into the vault on first use.
/// </summary>
internal static class RdpCredentialService
{
    private const string GENERIC_PREFIX = "FluentRDP/";
    private const string TERMSRV_PREFIX = "TERMSRV/";

    /// <summary>
    /// Returns the saved username when a readable password exists for this host.
    /// Triggers a one-time migration from the credential manager when needed.
    /// </summary>
    public static string? CredentialsExist(string? hostname)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            return null;

        var (user, password) = LoadCredentials(hostname);
        return string.IsNullOrWhiteSpace(password) ? null : user;
    }

    /// <summary>
    /// Loads the saved password for an RDP connection from the local vault.
    /// Migrates any credential-manager value into the vault on first read.
    /// </summary>
    public static (string? UserName, string? Password) LoadCredentials(string? hostname)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            return (null, null);

        // 1) Prefer our own vault - DPAPI protected and guaranteed readable.
        var record = ConnectionsStoreService.Find(hostname);
        if (record != null && !string.IsNullOrWhiteSpace(record.EncryptedPassword))
        {
            var password = ConnectionsStoreService.Decrypt(record.EncryptedPassword);
            if (!string.IsNullOrWhiteSpace(password))
                return (record.Username, password);
        }

        // 2) Migrate a credential saved by an older build from the credential
        //    manager. Only Generic credentials expose a readable password.
        var migrated = MigrateFromCredentialManager(hostname);
        if (!string.IsNullOrWhiteSpace(migrated.Password))
            return migrated;

        return (null, null);
    }

    /// <summary>
    /// Saves the account and password into the local encrypted vault.
    /// Alias/domain metadata is preserved when already present.
    /// </summary>
    public static void SaveCredentials(
        string hostname,
        string userName,
        string? password,
        string? alias = null,
        string? domain = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hostname);
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        var encrypted = ConnectionsStoreService.Encrypt(password ?? string.Empty);
        ConnectionsStoreService.Upsert(hostname, record =>
        {
            record.Username = userName;
            record.EncryptedPassword = encrypted;
            if (alias != null)
                record.Alias = alias;
            if (domain != null)
                record.Domain = domain;
        });
    }

    /// <summary>
    /// Removes the saved password for a host and cleans up legacy credential
    /// manager entries left by older builds.
    /// </summary>
    public static void RemoveCredentials(string? hostname)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            return;

        var record = ConnectionsStoreService.Find(hostname);
        if (record != null)
        {
            ConnectionsStoreService.Upsert(record.Hostname, r =>
            {
                r.EncryptedPassword = null;
                r.Username = null;
            });
        }

        foreach (var target in GetGenericTargets(hostname))
            Interop.CredDelete(target, Interop.CredentialType.Generic, 0);
        foreach (var target in GetTermsrvTargets(hostname))
            Interop.CredDelete(target, Interop.CredentialType.DomainPassword, 0);
    }

    private static (string? UserName, string? Password) MigrateFromCredentialManager(string hostname)
    {
        foreach (var target in GetGenericTargets(hostname))
        {
            var result = Interop.CredRead(target, Interop.CredentialType.Generic, 0, out var credentialPtr);
            if (!result || credentialPtr == IntPtr.Zero)
                continue;

            try
            {
                var credential = Marshal.PtrToStructure<Interop.CREDENTIAL>(credentialPtr);
                var userName = credential.UserName != IntPtr.Zero
                    ? Marshal.PtrToStringUni(credential.UserName)
                    : null;
                string? password = null;
                if (credential.CredentialBlob != IntPtr.Zero && credential.CredentialBlobSize > 0)
                {
                    var blob = new byte[credential.CredentialBlobSize];
                    Marshal.Copy(credential.CredentialBlob, blob, 0, blob.Length);
                    password = Encoding.Unicode.GetString(blob);
                }

                if (string.IsNullOrWhiteSpace(password))
                    continue;

                // Persist into the vault so subsequent loads never touch the
                // credential manager again.
                SaveCredentials(hostname, userName ?? string.Empty, password);
                return (userName, password);
            }
            finally
            {
                Interop.CredFree(credentialPtr);
            }
        }

        return (null, null);
    }

    private static string[] GetGenericTargets(string hostname)
    {
        var canonical = GetCanonicalHost(hostname.Trim());
        var raw = hostname.Trim();
        if (string.Equals(canonical, raw, StringComparison.OrdinalIgnoreCase))
            return [$"{GENERIC_PREFIX}{canonical}"];
        return [$"{GENERIC_PREFIX}{canonical}", $"{GENERIC_PREFIX}{raw}"];
    }

    private static string[] GetTermsrvTargets(string hostname)
    {
        var canonical = GetCanonicalHost(hostname.Trim());
        var raw = hostname.Trim();
        if (string.Equals(canonical, raw, StringComparison.OrdinalIgnoreCase))
            return [$"{TERMSRV_PREFIX}{canonical}"];
        return [$"{TERMSRV_PREFIX}{canonical}", $"{TERMSRV_PREFIX}{raw}"];
    }

    private static string GetCanonicalHost(string hostname)
    {
        if (hostname.StartsWith('['))
        {
            var close = hostname.IndexOf(']');
            return close > 0 ? hostname[..(close + 1)].Trim('[', ']') : hostname;
        }

        var firstColon = hostname.IndexOf(':');
        if (firstColon > 0 && firstColon == hostname.LastIndexOf(':'))
            return hostname[..firstColon];

        return hostname;
    }
}
