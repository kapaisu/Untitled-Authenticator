using System.Text;
using UntitedAuthenticator.App.Services;

namespace UntitedAuthenticator.Tests;

public class Base32Tests
{
    [Theory]
    [InlineData("MY======",         "f")]
    [InlineData("MZXQ====",         "fo")]
    [InlineData("MZXW6===",         "foo")]
    [InlineData("MZXW6YQ=",         "foob")]
    [InlineData("MZXW6YTB",         "fooba")]
    [InlineData("MZXW6YTBOI======", "foobar")]
    public void Rfc4648_Decode_Vectors(string encoded, string plain)
    {
        Assert.Equal(plain, Encoding.ASCII.GetString(Base32.Decode(encoded)));
    }

    [Fact]
    public void Decode_Is_Case_Insensitive_And_Ignores_Whitespace()
    {
        var a = Encoding.ASCII.GetString(Base32.Decode("mzxw6ytbOI======"));
        var b = Encoding.ASCII.GetString(Base32.Decode("MZXW 6YTB OI"));
        Assert.Equal("foobar", a);
        Assert.Equal("foobar", b);
    }

    [Fact]
    public void IsValid_Rejects_Non_Alphabet()
    {
        Assert.True(Base32.IsValid("JBSWY3DPEHPK3PXP"));
        Assert.True(Base32.IsValid("jbswy3dpehpk3pxp"));
        Assert.True(Base32.IsValid("has spaces JBSW"));
        Assert.False(Base32.IsValid("nope!"));
        Assert.False(Base32.IsValid("01234567"));
        Assert.False(Base32.IsValid(""));
    }
}
