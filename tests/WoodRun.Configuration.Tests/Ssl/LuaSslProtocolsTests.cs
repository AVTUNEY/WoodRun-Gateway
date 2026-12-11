using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Ssl;

public sealed class LuaSslProtocolsTests
{
    [Fact]
    public void Load_UsesTls12And13ByDefault()
    {
        var configuration = TestConfiguration.LoadValid();

        Assert.Equal("TLSv1.2 TLSv1.3", configuration.Text("nginx_http_lua_ssl_protocols"));
        Assert.Equal("TLSv1.2 TLSv1.3", configuration.Text("nginx_stream_lua_ssl_protocols"));
        Assert.Equal("TLSv1.2 TLSv1.3", configuration.Tls.UpstreamProtocols);
    }

    [Fact]
    public void Load_UsesTheConfiguredProtocols()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["lua_ssl_protocols"] = "TLSv1.2" });

        Assert.Equal("TLSv1.2", configuration.Text("nginx_http_lua_ssl_protocols"));
        Assert.Equal("TLSv1.2", configuration.Text("nginx_stream_lua_ssl_protocols"));
    }

    [Fact]
    public void Load_AllowsDifferentHttpAndStreamProtocols()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new()
        {
            ["nginx_http_lua_ssl_protocols"] = "TLSv1.2",
            ["nginx_stream_lua_ssl_protocols"] = "TLSv1.3",
        });

        Assert.Equal("TLSv1.2", configuration.Text("nginx_http_lua_ssl_protocols"));
        Assert.Equal("TLSv1.3", configuration.Text("nginx_stream_lua_ssl_protocols"));
    }
}
