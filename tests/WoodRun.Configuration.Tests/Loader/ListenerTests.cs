using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Loader;

public sealed class ListenerTests
{
    private const string Loopback6 = "[0000:0000:0000:0000:0000:0000:0000:0001]";
    private const string Any6 = "[0000:0000:0000:0000:0000:0000:0000:0000]";

    [Fact]
    public void Load_ExtractsFlagsPortsAndIpsFromDefaultListeners()
    {
        var listeners = TestConfiguration.LoadValid().Listeners;

        AssertListener(listeners.Admin[0], "127.0.0.1", 8001, ssl: false, http2: false, "127.0.0.1:8001 reuseport backlog=16384");
        AssertListener(listeners.Admin[1], "127.0.0.1", 8444, ssl: true, http2: true, "127.0.0.1:8444 ssl reuseport backlog=16384");
        AssertListener(listeners.AdminGui[0], "0.0.0.0", 8002, ssl: false, http2: false, "0.0.0.0:8002");
        AssertListener(listeners.AdminGui[1], "0.0.0.0", 8445, ssl: true, http2: false, "0.0.0.0:8445 ssl");
        AssertListener(listeners.Proxy[0], "0.0.0.0", 8000, ssl: false, http2: false, "0.0.0.0:8000 reuseport backlog=16384");
        AssertListener(listeners.Proxy[1], "0.0.0.0", 8443, ssl: true, http2: true, "0.0.0.0:8443 ssl reuseport backlog=16384");
        Assert.True(listeners.Proxy[1].ReusePort);
        Assert.Equal(16384, listeners.Proxy[1].Backlog);
    }

    [Fact]
    public void Load_ParsesIpv6Listeners()
    {
        var listeners = TestConfiguration.LoadValid(overrides: new()
        {
            ["proxy_listen"] = "[::]:8000, [::]:8443 ssl",
            ["admin_listen"] = "[::1]:8001, [::1]:8444 ssl",
            ["admin_gui_listen"] = "[::1]:8002, [::1]:8445 ssl",
        }).Listeners;

        AssertListener(listeners.Admin[0], Loopback6, 8001, ssl: false, http2: false, Loopback6 + ":8001");
        AssertListener(listeners.Admin[1], Loopback6, 8444, ssl: true, http2: false, Loopback6 + ":8444 ssl");
        AssertListener(listeners.AdminGui[0], Loopback6, 8002, ssl: false, http2: false, Loopback6 + ":8002");
        AssertListener(listeners.AdminGui[1], Loopback6, 8445, ssl: true, http2: false, Loopback6 + ":8445 ssl");
        AssertListener(listeners.Proxy[0], Any6, 8000, ssl: false, http2: false, Any6 + ":8000");
        AssertListener(listeners.Proxy[1], Any6, 8443, ssl: true, http2: false, Any6 + ":8443 ssl");
    }

    [Fact]
    public void Load_ExtractsSslFlagsProperly_WhenHostnamesContainThem()
    {
        var listeners = TestConfiguration.LoadValid(overrides: new()
        {
            ["proxy_listen"] = "ssl.myname.test:8000",
            ["admin_listen"] = "ssl.myname.test:8001",
            ["admin_gui_listen"] = "ssl.myname.test:8002",
        }).Listeners;

        Assert.Equal("ssl.myname.test", listeners.Proxy[0].Ip);
        Assert.False(listeners.Proxy[0].Ssl);
        Assert.Equal("ssl.myname.test", listeners.Admin[0].Ip);
        Assert.False(listeners.Admin[0].Ssl);
        Assert.Equal("ssl.myname.test", listeners.AdminGui[0].Ip);
        Assert.False(listeners.AdminGui[0].Ssl);

        listeners = TestConfiguration.LoadValid(overrides: new()
        {
            ["proxy_listen"] = "ssl_myname.test:8000 ssl",
            ["admin_listen"] = "ssl_myname.test:8001 ssl",
            ["admin_gui_listen"] = "ssl_myname.test:8002 ssl",
        }).Listeners;

        Assert.Equal("ssl_myname.test", listeners.Proxy[0].Ip);
        Assert.True(listeners.Proxy[0].Ssl);
        Assert.Equal("ssl_myname.test", listeners.Admin[0].Ip);
        Assert.True(listeners.Admin[0].Ssl);
        Assert.Equal("ssl_myname.test", listeners.AdminGui[0].Ip);
        Assert.True(listeners.AdminGui[0].Ssl);
    }

    [Fact]
    public void Load_ExtractsOffFromListeners()
    {
        var listeners = TestConfiguration.LoadValid(overrides: new()
        {
            ["proxy_listen"] = "off",
            ["admin_listen"] = "off",
            ["admin_gui_listen"] = "off",
        }).Listeners;

        Assert.Empty(listeners.Proxy);
        Assert.Empty(listeners.Admin);
        Assert.Empty(listeners.AdminGui);

        listeners = TestConfiguration.LoadValid(overrides: new()
        {
            ["proxy_listen"] = "off, 0.0.0.0:9000",
            ["admin_listen"] = "off, 127.0.0.1:9001",
            ["admin_gui_listen"] = "off, 127.0.0.1:9002",
        }).Listeners;

        Assert.Empty(listeners.Proxy);
        Assert.Empty(listeners.Admin);
        Assert.Empty(listeners.AdminGui);

        listeners = TestConfiguration.LoadValid(overrides: new()
        {
            ["proxy_listen"] = "offshore.test:9000",
            ["admin_listen"] = "offshore.test:9001",
            ["admin_gui_listen"] = "offshore.test:9002",
        }).Listeners;

        Assert.Equal("offshore.test", listeners.Proxy[0].Ip);
        Assert.Equal("offshore.test", listeners.Admin[0].Ip);
        Assert.Equal("offshore.test", listeners.AdminGui[0].Ip);
    }

    private static void AssertListener(Listener listener, string ip, int port, bool ssl, bool http2, string normalized)
    {
        Assert.Equal(ip, listener.Ip);
        Assert.Equal(port, listener.Port);
        Assert.Equal(ssl, listener.Ssl);
        Assert.Equal(http2, listener.Http2);
        Assert.Equal(normalized, listener.Normalized);
    }
}
