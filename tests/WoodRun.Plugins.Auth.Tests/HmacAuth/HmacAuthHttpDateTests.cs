using WoodRun.Plugins.Auth.HmacAuth;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthHttpDateTests
{
    [Theory]
    [InlineData("Sun, 06 Nov 1994 08:49:37 GMT", 784111777)]
    [InlineData("Sunday, 06-Nov-94 08:49:37 GMT", 784111777)]
    [InlineData("Sun Nov  6 08:49:37 1994", 784111777)]
    [InlineData("Sun Nov 16 08:49:37 1994", 784975777)]
    [InlineData("Thu, 10 Dec 2026 12:00:00 GMT", 1796904000)]
    [InlineData("Thu, 29 Feb 2024 00:00:00 GMT", 1709164800)]
    [InlineData("Mon, 10 Dec 2026 12:00:00 anything", 1796904000)]
    [InlineData("Thu, 01 Jan 1970 00:00:00 GMT", 0)]
    public void Parses_the_formats_nginx_accepts(string value, long expected)
    {
        Assert.True(HmacAuthHttpDate.TryParse(value, out var seconds));
        Assert.Equal(expected, seconds);
    }

    [Theory]
    [InlineData("wrong date")]
    [InlineData("")]
    [InlineData("Thu, 29 Feb 2023 00:00:00 GMT")]
    [InlineData("Thu, 31 Apr 2026 00:00:00 GMT")]
    [InlineData("Thu, 10 Dec 2026 24:00:00 GMT")]
    [InlineData("Thu, 10 Xyz 2026 12:00:00 GMT")]
    [InlineData("Thu, 10 Dec 2026 12:00")]
    [InlineData("Wed, 31 Dec 1969 23:59:59 GMT")]
    public void Rejects_what_nginx_rejects(string value) =>
        Assert.False(HmacAuthHttpDate.TryParse(value, out _));
}
