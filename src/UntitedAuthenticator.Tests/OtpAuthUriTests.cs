using UntitedAuthenticator.App.Services;

namespace UntitedAuthenticator.Tests;

public class OtpAuthUriTests
{
    [Fact]
    public void Parses_Full_Uri()
    {
        var d = OtpAuthUri.Parse("otpauth://totp/GitHub:user@example.com?secret=JBSWY3DPEHPK3PXP&issuer=GitHub&algorithm=SHA1&digits=6&period=30");
        Assert.Equal("GitHub", d.Service);
        Assert.Equal("user@example.com", d.AccountName);
        Assert.Equal("JBSWY3DPEHPK3PXP", d.Secret);
        Assert.Equal("SHA1", d.Algorithm);
        Assert.Equal(6, d.Digits);
        Assert.Equal(30, d.Period);
    }

    [Fact]
    public void Prefers_Issuer_Query_Over_Label()
    {
        var d = OtpAuthUri.Parse("otpauth://totp/OldIssuer:me?secret=JBSWY3DPEHPK3PXP&issuer=NewIssuer");
        Assert.Equal("NewIssuer", d.Service);
        Assert.Equal("me", d.AccountName);
    }

    [Fact]
    public void Handles_Missing_Optional_Params()
    {
        var d = OtpAuthUri.Parse("otpauth://totp/Google:foo@bar.com?secret=JBSWY3DPEHPK3PXP");
        Assert.Equal("Google", d.Service);
        Assert.Equal("foo@bar.com", d.AccountName);
        Assert.Equal("SHA1", d.Algorithm);
        Assert.Equal(6, d.Digits);
        Assert.Equal(30, d.Period);
    }

    [Fact]
    public void Handles_Url_Encoded_Label()
    {
        var d = OtpAuthUri.Parse("otpauth://totp/Acme%20Inc%3Auser%40acme.com?secret=JBSWY3DPEHPK3PXP");
        Assert.Equal("Acme Inc", d.Service);
        Assert.Equal("user@acme.com", d.AccountName);
    }

    [Fact]
    public void Normalizes_Non_Standard_Algorithm()
    {
        var d = OtpAuthUri.Parse("otpauth://totp/X:y?secret=JBSWY3DPEHPK3PXP&algorithm=sha-256");
        Assert.Equal("SHA256", d.Algorithm);
    }

    [Fact]
    public void Clamps_Digits_And_Period_To_Defaults()
    {
        var d = OtpAuthUri.Parse("otpauth://totp/X:y?secret=JBSWY3DPEHPK3PXP&digits=99&period=0");
        Assert.Equal(6, d.Digits);
        Assert.Equal(30, d.Period);
    }

    [Fact]
    public void Rejects_Missing_Secret()
    {
        Assert.Throws<System.ArgumentException>(() =>
            OtpAuthUri.Parse("otpauth://totp/X:y?issuer=Z"));
    }

    [Fact]
    public void Rejects_Non_Otpauth_Uri()
    {
        Assert.False(OtpAuthUri.IsOtpAuthUri("JBSWY3DPEHPK3PXP"));
        Assert.False(OtpAuthUri.IsOtpAuthUri("https://example.com"));
        Assert.False(OtpAuthUri.IsOtpAuthUri(""));
        Assert.True(OtpAuthUri.IsOtpAuthUri("otpauth://totp/X?secret=A"));
    }
}
