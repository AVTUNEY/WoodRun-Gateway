using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Tests.Pipeline;

public sealed class RequestPartsTests
{
    [Theory]
    [InlineData("/a/b?c=d", "/a/b?c=d")]
    [InlineData("/a b", "/a%20b")]
    [InlineData("/é", "/%C3%A9")]
    [InlineData("/a\"<>", "/a%22%3C%3E")]
    [InlineData("/%41[x]", "/%41[x]")]
    public void Escapes_like_the_reference_gateway(string input, string expected) => Assert.Equal(expected, UriEscaper.Escape(input));

    [Fact]
    public void Query_arguments_decode_and_repeat()
    {
        var arguments = QueryArguments.Parse("?a=1&a=2&b&c=%20x+y&=skip");

        Assert.Equal(["1", "2"], arguments["a"]);
        Assert.Equal([""], arguments["b"]);
        Assert.Equal([" x y"], arguments["c"]);
        Assert.False(arguments.ContainsKey(""));
    }

    [Theory]
    [InlineData("example.com", 80, "http", "example.com")]
    [InlineData("example.com", 8080, "http", "example.com:8080")]
    [InlineData("example.com", 443, "https", "example.com")]
    [InlineData("example.com", 443, "http", "example.com:443")]
    [InlineData("example.com", 80, "grpc", "example.com")]
    public void Upstream_host_header_omits_default_ports(string host, int port, string scheme, string expected) =>
        Assert.Equal(expected, UpstreamPlans.HostHeader(host, port, scheme));
}
