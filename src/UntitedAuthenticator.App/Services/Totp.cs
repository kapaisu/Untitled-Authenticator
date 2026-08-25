using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace UntitedAuthenticator.App.Services;

public enum HashAlgo { Sha1, Sha256, Sha512 }

public static class Totp
{
    public static HashAlgo ParseAlgorithm(string name)
    {
        var n = (name ?? "SHA1").Trim().ToUpperInvariant().Replace("-", "");
        return n switch
        {
            "SHA1" => HashAlgo.Sha1,
            "SHA256" => HashAlgo.Sha256,
            "SHA512" => HashAlgo.Sha512,
            _ => throw new ArgumentException($"unsupported algorithm: {name}")
        };
    }

    public static string Hotp(byte[] key, long counter, int digits = 6, HashAlgo algo = HashAlgo.Sha1)
    {
        if (key is null) throw new ArgumentNullException(nameof(key));
        if (counter < 0) throw new ArgumentException("counter must be non-negative");
        if (digits < 6 || digits > 8) throw new ArgumentException("digits must be 6, 7, or 8");

        Span<byte> ctrBuf = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(ctrBuf, counter);

        using HMAC hmac = algo switch
        {
            HashAlgo.Sha1 => new HMACSHA1(key),
            HashAlgo.Sha256 => new HMACSHA256(key),
            HashAlgo.Sha512 => new HMACSHA512(key),
            _ => throw new ArgumentOutOfRangeException(nameof(algo))
        };
        var hash = hmac.ComputeHash(ctrBuf.ToArray());
        int offset = hash[^1] & 0x0f;
        int binary =
            ((hash[offset] & 0x7f) << 24) |
            ((hash[offset + 1] & 0xff) << 16) |
            ((hash[offset + 2] & 0xff) << 8) |
            (hash[offset + 3] & 0xff);
        int mod = (int)Math.Pow(10, digits);
        return (binary % mod).ToString().PadLeft(digits, '0');
    }

    public static string Compute(byte[] key, DateTimeOffset time, int step = 30, int digits = 6, HashAlgo algo = HashAlgo.Sha1, long t0 = 0)
    {
        long seconds = time.ToUnixTimeSeconds();
        long counter = (seconds - t0) / step;
        return Hotp(key, counter, digits, algo);
    }

    public static string ComputeFromBase32(string secret, DateTimeOffset time, int step = 30, int digits = 6, HashAlgo algo = HashAlgo.Sha1)
        => Compute(Base32.Decode(secret), time, step, digits, algo);

    public static int RemainingSeconds(int step, DateTimeOffset time)
    {
        long seconds = time.ToUnixTimeSeconds();
        return step - (int)(seconds % step);
    }
}
