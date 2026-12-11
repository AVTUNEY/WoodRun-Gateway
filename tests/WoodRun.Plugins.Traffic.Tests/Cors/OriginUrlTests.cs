using WoodRun.Plugins.Traffic.Cors;

namespace WoodRun.Plugins.Traffic.Tests.Cors;

public sealed class OriginUrlTests
{
    [Theory]
    [InlineData("http://foo.test", "http://foo.test", "foo.test")]
    [InlineData("http://foo.test:80", "http://foo.test", "foo.test")]
    [InlineData("https://foo.test:443", "https://foo.test", "foo.test")]
    [InlineData("https://foo.test:80", "https://foo.test:80", "foo.test")]
    [InlineData("http://user@foo.test:8000/path", "http://foo.test:8000", "foo.test")]
    [InlineData("http://[::1]:9000", "http://::1:9000", "::1")]
    [InlineData("foo.test", "foo.test", "foo.test")]
    [InlineData("localhost:8080", "localhost:8080", "localhost:8080")]
    public void Normalizes_like_luasocket(string origin, string domain, string host) =>
        Assert.Equal(new NormalizedOrigin(domain, host), OriginUrl.Normalize(origin));
}
