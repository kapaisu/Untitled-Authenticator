using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using UntitedAuthenticator.App.Models;

namespace UntitedAuthenticator.App.Services;

public sealed class Vault
{
    private static readonly byte[] Magic = Encoding.UTF8.GetBytes("UA1\n");

    public string FilePath { get; }
    public bool EncryptionAvailable { get; }
    public List<Account> Accounts { get; private set; } = new();

    public Vault(string filePath)
    {
        FilePath = filePath;
        EncryptionAvailable = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
    }

    public static string DefaultPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "UntitedAuthenticator");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "vault.dat");
    }

    public void Load()
    {
        if (!File.Exists(FilePath)) { Accounts = new(); return; }
        var raw = File.ReadAllBytes(FilePath);
        if (raw.Length == 0) { Accounts = new(); return; }

        byte[] jsonBytes;
        if (raw.Length >= Magic.Length && raw.AsSpan(0, Magic.Length).SequenceEqual(Magic))
        {
            if (!EncryptionAvailable)
                throw new InvalidOperationException("Vault is encrypted but DPAPI is unavailable on this platform.");
            var cipher = raw.AsSpan(Magic.Length).ToArray();
#pragma warning disable CA1416
            jsonBytes = ProtectedData.Unprotect(cipher, null, DataProtectionScope.CurrentUser);
#pragma warning restore CA1416
        }
        else
        {
            jsonBytes = raw;
        }

        var doc = JsonSerializer.Deserialize<VaultFile>(jsonBytes, JsonOpts)
            ?? throw new InvalidDataException("vault: parse failed");
        Accounts = doc.Accounts ?? new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        VaultBackup.WriteRotatingBackup(FilePath);
        var json = JsonSerializer.SerializeToUtf8Bytes(new VaultFile { Version = 1, Accounts = Accounts }, JsonOpts);
        byte[] output;
        if (EncryptionAvailable)
        {
#pragma warning disable CA1416
            var cipher = ProtectedData.Protect(json, null, DataProtectionScope.CurrentUser);
#pragma warning restore CA1416
            output = new byte[Magic.Length + cipher.Length];
            Buffer.BlockCopy(Magic, 0, output, 0, Magic.Length);
            Buffer.BlockCopy(cipher, 0, output, Magic.Length, cipher.Length);
        }
        else
        {
            output = json;
        }
        var tmp = FilePath + ".tmp";
        File.WriteAllBytes(tmp, output);
        if (File.Exists(FilePath)) File.Delete(FilePath);
        File.Move(tmp, FilePath);
    }

    public Account Add(string service, string accountName, string secret, int digits, int period, string algorithm)
    {
        if (string.IsNullOrWhiteSpace(service)) throw new ArgumentException("service required");
        if (string.IsNullOrWhiteSpace(accountName)) throw new ArgumentException("account required");
        if (!Base32.IsValid(secret)) throw new ArgumentException("secret must be a valid Base32 string (A-Z, 2-7)");
        if (digits < 6 || digits > 8) throw new ArgumentException("digits must be 6, 7, or 8");
        if (period < 10 || period > 120) throw new ArgumentException("period must be between 10 and 120 seconds");
        _ = Totp.ParseAlgorithm(algorithm);

        var acc = new Account
        {
            Id = Account.NewId(),
            Service = service.Trim(),
            AccountName = accountName.Trim(),
            Secret = Base32.Normalize(secret),
            Digits = digits,
            Period = period,
            Algorithm = algorithm.ToUpperInvariant(),
            CreatedAt = DateTime.UtcNow
        };
        Accounts.Add(acc);
        Save();
        return acc;
    }

    public int MergeImport(IEnumerable<Account> incoming)
    {
        int added = 0;
        foreach (var a in incoming)
        {
            if (Accounts.Any(x =>
                    string.Equals(x.Service, a.Service, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(x.AccountName, a.AccountName, StringComparison.OrdinalIgnoreCase)
                    && x.Secret == a.Secret))
                continue;
            a.Id = string.IsNullOrEmpty(a.Id) ? Account.NewId() : a.Id;
            Accounts.Add(a);
            added++;
        }
        if (added > 0) Save();
        return added;
    }

    public bool Remove(string id)
    {
        var before = Accounts.Count;
        Accounts = Accounts.Where(a => a.Id != id).ToList();
        if (Accounts.Count != before) { Save(); return true; }
        return false;
    }

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private sealed class VaultFile
    {
        public int Version { get; set; }
        public List<Account>? Accounts { get; set; }
    }
}
