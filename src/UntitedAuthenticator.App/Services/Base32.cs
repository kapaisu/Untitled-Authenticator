using System;
using System.Collections.Generic;

namespace UntitedAuthenticator.App.Services;

public static class Base32
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private static readonly Dictionary<char, int> Map = BuildMap();

    private static Dictionary<char, int> BuildMap()
    {
        var m = new Dictionary<char, int>(Alphabet.Length);
        for (int i = 0; i < Alphabet.Length; i++) m[Alphabet[i]] = i;
        return m;
    }

    public static string Normalize(string input)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));
        var s = input.ToUpperInvariant();
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (char.IsWhiteSpace(c) || c == '-') continue;
            if (c == '=') break;
            sb.Append(c);
        }
        return sb.ToString();
    }

    public static bool IsValid(string input)
    {
        if (input is null) return false;
        var s = Normalize(input);
        if (s.Length == 0) return false;
        foreach (var c in s) if (!Map.ContainsKey(c)) return false;
        return true;
    }

    public static byte[] Decode(string input)
    {
        var s = Normalize(input);
        if (s.Length == 0) throw new ArgumentException("empty secret");
        int bits = 0, value = 0;
        var output = new List<byte>((s.Length * 5) / 8 + 1);
        foreach (var c in s)
        {
            if (!Map.TryGetValue(c, out var v))
                throw new ArgumentException($"invalid base32 character: {c}");
            value = (value << 5) | v;
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                output.Add((byte)((value >> bits) & 0xff));
            }
        }
        return output.ToArray();
    }
}
