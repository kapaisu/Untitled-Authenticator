using System;
using System.Collections.Generic;

namespace UntitedAuthenticator.App.Services;

public sealed record OtpAuthDetails(
    string Service,
    string AccountName,
    string Secret,
    int Digits,
    int Period,
    string Algorithm);

public static class OtpAuthUri
{
    public static bool IsOtpAuthUri(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        return input.TrimStart().StartsWith("otpauth://totp/", StringComparison.OrdinalIgnoreCase);
    }

    public static OtpAuthDetails Parse(string input)
    {
        if (!IsOtpAuthUri(input))
            throw new ArgumentException("Not an otpauth:// TOTP URI");

        var uri = new Uri(input.Trim());
        var label = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));

        string issuerFromLabel = "";
        string account = label;
        var colon = label.IndexOf(':');
        if (colon > 0)
        {
            issuerFromLabel = label.Substring(0, colon).Trim();
            account = label.Substring(colon + 1).Trim();
        }

        var query = ParseQuery(uri.Query);
        var secret = query.GetValueOrDefault("secret", "").Trim();
        if (secret.Length == 0)
            throw new ArgumentException("otpauth URI missing 'secret' parameter");

        var issuer = query.GetValueOrDefault("issuer", issuerFromLabel).Trim();
        if (string.IsNullOrWhiteSpace(issuer)) issuer = "Unknown";

        int digits = 6;
        if (query.TryGetValue("digits", out var d) && int.TryParse(d, out var dp)) digits = dp;
        if (digits < 6 || digits > 8) digits = 6;

        int period = 30;
        if (query.TryGetValue("period", out var p) && int.TryParse(p, out var pp)) period = pp;
        if (period < 10 || period > 120) period = 30;

        var algorithm = query.GetValueOrDefault("algorithm", "SHA1").Trim().ToUpperInvariant().Replace("-", "");
        if (algorithm != "SHA1" && algorithm != "SHA256" && algorithm != "SHA512") algorithm = "SHA1";

        return new OtpAuthDetails(issuer, account, secret, digits, period, algorithm);
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(query)) return result;
        var q = query.StartsWith("?") ? query.Substring(1) : query;
        foreach (var pair in q.Split('&'))
        {
            if (pair.Length == 0) continue;
            var eq = pair.IndexOf('=');
            var key = eq < 0 ? pair : pair.Substring(0, eq);
            var val = eq < 0 ? "" : pair.Substring(eq + 1);
            result[Uri.UnescapeDataString(key)] = Uri.UnescapeDataString(val);
        }
        return result;
    }
}
