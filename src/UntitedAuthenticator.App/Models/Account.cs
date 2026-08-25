using System;

namespace UntitedAuthenticator.App.Models;

public sealed class Account
{
    public string Id { get; set; } = "";
    public string Service { get; set; } = "";
    public string AccountName { get; set; } = "";
    public string Secret { get; set; } = "";
    public int Digits { get; set; } = 6;
    public int Period { get; set; } = 30;
    public string Algorithm { get; set; } = "SHA1";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public static string NewId()
    {
        var bytes = new byte[9];
        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
