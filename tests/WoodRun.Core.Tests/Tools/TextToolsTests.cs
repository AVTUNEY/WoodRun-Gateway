using WoodRun.Core.Tools;

namespace WoodRun.Core.Tests.Tools;

public sealed class TextToolsTests
{
    private const string HeaderCharacters = "_-0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private const string CookieCharacters = "~`|!#$%&'*+-._-^0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    [Fact(DisplayName = "validate_header_name() validates header names")]
    public void Validate_header_name_validates_header_names()
    {
        foreach (var character in Latin1Characters())
        {
            var isAllowed = HeaderCharacters.Contains(character, StringComparison.Ordinal);
            Assert.Equal(isAllowed, HttpTokens.FindHeaderNameError(character) is null);
        }
    }

    [Fact(DisplayName = "validate_cookie_name() validates cookie names")]
    public void Validate_cookie_name_validates_cookie_names()
    {
        foreach (var character in Latin1Characters())
        {
            var isAllowed = CookieCharacters.Contains(character, StringComparison.Ordinal);
            Assert.Equal(isAllowed, HttpTokens.FindCookieNameError(character) is null);
        }
    }

    [Fact(DisplayName = "validates UTF-8 the way validate_utf8 does")]
    public void Validates_utf8_like_validate_utf8()
    {
        Assert.True(Utf8Text.IsValid("hello"));
        Assert.True(Utf8Text.IsValid("孔 Конг 🦍"));
        Assert.Equal(1, Utf8Text.FindInvalidPosition("\uD800"));
        Assert.Equal(2, Utf8Text.FindInvalidPosition("i\uDD95"));
    }

    [Theory(DisplayName = "normalizes URIs like the reference URI normalizer")]
    [InlineData("", "")]
    [InlineData("/", "/")]
    [InlineData("/%c3%A4", "/ä")]
    [InlineData("/%20", "/ ")]
    [InlineData("/%25", "/%25")]
    [InlineData("/%2f", "/%2F")]
    [InlineData("/a/./b", "/a/b")]
    [InlineData("/a/../b", "/b")]
    [InlineData("/a//b", "/a/b")]
    [InlineData("/a/b/..", "/a/")]
    [InlineData("/../a", "/a")]
    public void Normalizes_uris(string uri, string expected) => Assert.Equal(expected, UriNormalizer.Normalize(uri, mergeSlashes: true));

    [Fact(DisplayName = "parses URLs like socket.url")]
    public void Parses_urls_like_socket_url()
    {
        var parsed = SocketUrl.Parse("https://user:pw@example.com:8443/path;p?q=1#frag")!;

        Assert.Equal("https", parsed.Scheme);
        Assert.Equal("user:pw", parsed.UserInfo);
        Assert.Equal("example.com", parsed.Host);
        Assert.Equal("8443", parsed.Port);
        Assert.Equal("/path", parsed.Path);
        Assert.Equal("p", parsed.Parameters);
        Assert.Equal("q=1", parsed.Query);
        Assert.Equal("frag", parsed.Fragment);
        Assert.Equal("::1", SocketUrl.Parse("http://[::1]:80")!.Host);
        Assert.Null(SocketUrl.Parse(""));
        Assert.Null(SocketUrl.Parse("example.com")!.Host);
    }

    [Fact(DisplayName = "checks IP and CIDR ranges")]
    public void Checks_ip_and_cidr_ranges()
    {
        Assert.True(IpAddresses.IsValidIpOrCidr("10.0.0.0/8"));
        Assert.True(IpAddresses.IsValidIpOrCidr("::/0"));
        Assert.False(IpAddresses.IsValidIpOrCidr("10.0.0.0/08"));
        Assert.False(IpAddresses.IsValidIpOrCidr("010.0.0.1"));
        Assert.True(IpAddresses.IsValidIpOrCidrV4("10.0.0.1"));
        Assert.False(IpAddresses.IsValidIpOrCidrV4("::1"));
        Assert.True(IpAddresses.IsValidIp("::ffff:1.2.3.4"));
        Assert.True(IpAddresses.IsValidIp("[::1]"));
    }

    private static IEnumerable<string> Latin1Characters() =>
        Enumerable.Range(1, 255).Select(static code => ((char)code).ToString());
}
