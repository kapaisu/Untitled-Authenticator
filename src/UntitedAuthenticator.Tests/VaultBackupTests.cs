using System;
using System.IO;
using System.Linq;
using UntitedAuthenticator.App.Models;
using UntitedAuthenticator.App.Services;

namespace UntitedAuthenticator.Tests;

public class VaultBackupTests : IDisposable
{
    private readonly string _dir;

    public VaultBackupTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "ua-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private static Account Make(string svc, string acc, string secret)
        => new() { Id = Account.NewId(), Service = svc, AccountName = acc, Secret = secret, Digits = 6, Period = 30, Algorithm = "SHA1" };

    [Fact]
    public void Export_Then_Import_RoundTrip()
    {
        var accounts = new[]
        {
            Make("Google", "a@example.com", "JBSWY3DPEHPK3PXP"),
            Make("GitHub", "dev", "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ")
        };
        var path = Path.Combine(_dir, "backup.uabackup");
        VaultBackup.ExportEncrypted(accounts, "correct horse battery staple", path);
        Assert.True(File.Exists(path));

        var restored = VaultBackup.ImportEncrypted(path, "correct horse battery staple");
        Assert.Equal(2, restored.Count);
        Assert.Equal("Google", restored[0].Service);
        Assert.Equal("JBSWY3DPEHPK3PXP", restored[0].Secret);
    }

    [Fact]
    public void Import_Wrong_Passphrase_Throws()
    {
        var path = Path.Combine(_dir, "backup.uabackup");
        VaultBackup.ExportEncrypted(new[] { Make("X", "y", "JBSWY3DPEHPK3PXP") }, "goodpassphrase", path);
        Assert.Throws<UnauthorizedAccessException>(() =>
            VaultBackup.ImportEncrypted(path, "wrongpassphrase"));
    }

    [Fact]
    public void Export_Rejects_Short_Passphrase()
    {
        var path = Path.Combine(_dir, "backup.uabackup");
        Assert.Throws<ArgumentException>(() =>
            VaultBackup.ExportEncrypted(new[] { Make("X", "y", "JBSWY3DPEHPK3PXP") }, "short", path));
    }

    [Fact]
    public void RotatingBackup_Keeps_Only_Last_N()
    {
        var vault = Path.Combine(_dir, "vault.dat");
        File.WriteAllBytes(vault, new byte[] { 1, 2, 3 });
        for (int i = 0; i < 8; i++)
        {
            VaultBackup.WriteRotatingBackup(vault, keep: 3);
            System.Threading.Thread.Sleep(1050);
        }
        var files = Directory.GetFiles(Path.Combine(_dir, "backups"), "vault-*.dat");
        Assert.True(files.Length <= 3, $"Expected <=3 backups, got {files.Length}");
    }

    [Fact]
    public void Import_Corrupt_File_Throws()
    {
        var path = Path.Combine(_dir, "corrupt.uabackup");
        File.WriteAllBytes(path, new byte[] { 0, 1, 2, 3, 4 });
        Assert.Throws<InvalidDataException>(() =>
            VaultBackup.ImportEncrypted(path, "anypassphrase"));
    }
}
