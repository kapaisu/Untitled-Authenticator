using System;
using System.Text;
using UntitedAuthenticator.App.Services;

namespace UntitedAuthenticator.Tests;

public class TotpTests
{
    private static readonly byte[] HotpKey = Encoding.ASCII.GetBytes("12345678901234567890");

    public static readonly TheoryData<long, string> HotpVectors = new()
    {
        { 0, "755224" }, { 1, "287082" }, { 2, "359152" }, { 3, "969429" },
        { 4, "338314" }, { 5, "254676" }, { 6, "287922" }, { 7, "162583" },
        { 8, "399871" }, { 9, "520489" }
    };

    [Theory]
    [MemberData(nameof(HotpVectors))]
    public void Rfc4226_Hotp_Vectors(long counter, string expected)
    {
        Assert.Equal(expected, Totp.Hotp(HotpKey, counter, 6, HashAlgo.Sha1));
    }

    private static readonly byte[] KeySha1 = Encoding.ASCII.GetBytes("12345678901234567890");
    private static readonly byte[] KeySha256 = Encoding.ASCII.GetBytes("12345678901234567890123456789012");
    private static readonly byte[] KeySha512 = Encoding.ASCII.GetBytes(
        "1234567890123456789012345678901234567890123456789012345678901234");

    public static readonly TheoryData<long, string, string> TotpVectors = new()
    {
        { 59L,          "SHA1",   "94287082" },
        { 59L,          "SHA256", "46119246" },
        { 59L,          "SHA512", "90693936" },
        { 1111111109L,  "SHA1",   "07081804" },
        { 1111111109L,  "SHA256", "68084774" },
        { 1111111109L,  "SHA512", "25091201" },
        { 1111111111L,  "SHA1",   "14050471" },
        { 1111111111L,  "SHA256", "67062674" },
        { 1111111111L,  "SHA512", "99943326" },
        { 1234567890L,  "SHA1",   "89005924" },
        { 1234567890L,  "SHA256", "91819424" },
        { 1234567890L,  "SHA512", "93441116" },
        { 2000000000L,  "SHA1",   "69279037" },
        { 2000000000L,  "SHA256", "90698825" },
        { 2000000000L,  "SHA512", "38618901" },
        { 20000000000L, "SHA1",   "65353130" },
        { 20000000000L, "SHA256", "77737706" },
        { 20000000000L, "SHA512", "47863826" }
    };

    private static byte[] KeyFor(string a) => a switch
    {
        "SHA1" => KeySha1,
        "SHA256" => KeySha256,
        "SHA512" => KeySha512,
        _ => throw new ArgumentException(a)
    };

    [Theory]
    [MemberData(nameof(TotpVectors))]
    public void Rfc6238_Totp_Vectors(long seconds, string algo, string expected)
    {
        var time = DateTimeOffset.FromUnixTimeSeconds(seconds);
        var code = Totp.Compute(KeyFor(algo), time, 30, 8, Totp.ParseAlgorithm(algo));
        Assert.Equal(expected, code);
    }

    [Fact]
    public void Truncates_To_Requested_Digits()
    {
        var t = DateTimeOffset.FromUnixTimeSeconds(59);
        var d8 = Totp.Compute(KeySha1, t, 30, 8, HashAlgo.Sha1);
        var d7 = Totp.Compute(KeySha1, t, 30, 7, HashAlgo.Sha1);
        var d6 = Totp.Compute(KeySha1, t, 30, 6, HashAlgo.Sha1);
        Assert.Equal("94287082", d8);
        Assert.Equal(d8[^7..], d7);
        Assert.Equal(d8[^6..], d6);
    }

    [Fact]
    public void Base32_Path_Matches_Buffer_Path()
    {
        var t = DateTimeOffset.FromUnixTimeSeconds(59);
        var codeBuf = Totp.Compute(KeySha1, t, 30, 8, HashAlgo.Sha1);
        var codeStr = Totp.ComputeFromBase32("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", t, 30, 8, HashAlgo.Sha1);
        Assert.Equal(codeBuf, codeStr);
    }
}
