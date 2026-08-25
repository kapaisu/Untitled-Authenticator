using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using UntitedAuthenticator.App.Models;

namespace UntitedAuthenticator.App.Services;

public static class VaultBackup
{
    private const string ExportMagic = "UAEXPORT1\n";
    private const int SaltLen = 16;
    private const int NonceLen = 12;
    private const int TagLen = 16;
    private const int Pbkdf2Iterations = 210_000;
    private const int KeyLen = 32;

    public static void ExportEncrypted(IEnumerable<Account> accounts, string passphrase, string outPath)
    {
        if (string.IsNullOrEmpty(passphrase) || passphrase.Length < 8)
            throw new ArgumentException("Passphrase must be at least 8 characters.");

        var json = JsonSerializer.SerializeToUtf8Bytes(new BackupFile
        {
            Version = 1,
            ExportedAt = DateTime.UtcNow,
            Accounts = accounts.ToList()
        });

        var salt = RandomNumberGenerator.GetBytes(SaltLen);
        var nonce = RandomNumberGenerator.GetBytes(NonceLen);
        var key = DeriveKey(passphrase, salt);

        var cipher = new byte[json.Length];
        var tag = new byte[TagLen];
        using (var aes = new AesGcm(key, TagLen))
        {
            aes.Encrypt(nonce, json, cipher, tag);
        }

        using var ms = new MemoryStream();
        var header = Encoding.UTF8.GetBytes(ExportMagic);
        ms.Write(header, 0, header.Length);
        ms.Write(salt, 0, salt.Length);
        ms.Write(nonce, 0, nonce.Length);
        ms.Write(tag, 0, tag.Length);
        ms.Write(cipher, 0, cipher.Length);

        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
        var tmp = outPath + ".tmp";
        File.WriteAllBytes(tmp, ms.ToArray());
        if (File.Exists(outPath)) File.Delete(outPath);
        File.Move(tmp, outPath);

        CryptographicOperations.ZeroMemory(key);
    }

    public static List<Account> ImportEncrypted(string path, string passphrase)
    {
        var raw = File.ReadAllBytes(path);
        var magic = Encoding.UTF8.GetBytes(ExportMagic);
        if (raw.Length < magic.Length + SaltLen + NonceLen + TagLen)
            throw new InvalidDataException("Backup file is too small or corrupt.");
        for (int i = 0; i < magic.Length; i++)
            if (raw[i] != magic[i]) throw new InvalidDataException("Not a valid Untited Authenticator backup file.");

        int offset = magic.Length;
        var salt = raw.AsSpan(offset, SaltLen).ToArray(); offset += SaltLen;
        var nonce = raw.AsSpan(offset, NonceLen).ToArray(); offset += NonceLen;
        var tag = raw.AsSpan(offset, TagLen).ToArray(); offset += TagLen;
        var cipher = raw.AsSpan(offset).ToArray();

        var key = DeriveKey(passphrase, salt);
        var plain = new byte[cipher.Length];
        try
        {
            using var aes = new AesGcm(key, TagLen);
            aes.Decrypt(nonce, cipher, tag, plain);
        }
        catch (CryptographicException)
        {
            throw new UnauthorizedAccessException("Wrong passphrase or backup file is corrupted.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        var doc = JsonSerializer.Deserialize<BackupFile>(plain)
            ?? throw new InvalidDataException("Backup: parse failed.");
        return doc.Accounts ?? new List<Account>();
    }

    private static byte[] DeriveKey(string passphrase, byte[] salt)
        => Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeyLen);

    public static void WriteRotatingBackup(string vaultPath, int keep = 5)
    {
        if (!File.Exists(vaultPath)) return;
        var dir = Path.Combine(Path.GetDirectoryName(vaultPath)!, "backups");
        Directory.CreateDirectory(dir);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        var target = Path.Combine(dir, $"vault-{stamp}.dat");
        File.Copy(vaultPath, target, overwrite: true);

        var files = new DirectoryInfo(dir)
            .GetFiles("vault-*.dat")
            .OrderByDescending(f => f.Name)
            .Skip(keep)
            .ToList();
        foreach (var f in files) { try { f.Delete(); } catch { } }
    }

    private sealed class BackupFile
    {
        public int Version { get; set; }
        public DateTime ExportedAt { get; set; }
        public List<Account>? Accounts { get; set; }
    }
}
