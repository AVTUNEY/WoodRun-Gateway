using WoodRun.Plugins.Auth.HmacAuth;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthBase64Tests
{
    [Theory]
    [InlineData("aGVsbG8=", "hello")]
    [InlineData("aGVsbG8", "hello")]
    [InlineData("aGVsbG8=ignored!!", "hello")]
    [InlineData("", "")]
    public void Decodes_like_nginx(string text, string expected)
    {
        var buffer = new byte[64];

        Assert.True(HmacAuthBase64.TryDecode(text, buffer, out var written));
        Assert.Equal(expected, System.Text.Encoding.ASCII.GetString(buffer, 0, written));
    }

    [Theory]
    [InlineData("not really a base64 encoded value!!!")]
    [InlineData("aGVsb")]
    [InlineData("aGVs bG8=")]
    public void Rejects_what_nginx_rejects(string text) =>
        Assert.False(HmacAuthBase64.TryDecode(text, new byte[64], out _));
}
