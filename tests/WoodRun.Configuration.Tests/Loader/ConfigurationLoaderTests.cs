using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Loader;

public sealed class ConfigurationLoaderTests
{
    [Fact]
    public void Load_UsesTheDefaults_WhenNothingIsGiven()
    {
        var configuration = TestConfiguration.LoadValid();

        Assert.NotNull(configuration.Text("lua_package_path"));
        Assert.Equal("woodrun woodrun", configuration.Text("nginx_main_user"));
        Assert.Equal("auto", configuration.Text("nginx_main_worker_processes"));
        Assert.Equal("eventual", configuration.Runtime.WorkerConsistency);
        Assert.Equal(["127.0.0.1:8001 reuseport backlog=16384", "127.0.0.1:8444 http2 ssl reuseport backlog=16384"], configuration.List("admin_listen"));
        Assert.Equal(["0.0.0.0:8000 reuseport backlog=16384", "0.0.0.0:8443 http2 ssl reuseport backlog=16384"], configuration.List("proxy_listen"));
        Assert.Equal(["0.0.0.0:8002", "0.0.0.0:8445 ssl"], configuration.List("admin_gui_listen"));
        Assert.Equal("/", configuration.AdminGui.Path);
        Assert.False(configuration.AdminGui.CspHeader);
        Assert.Equal("logs/admin_gui_access.log", configuration.AdminGui.AccessLog);
        Assert.Equal("logs/admin_gui_error.log", configuration.AdminGui.ErrorLog);
        Assert.Empty(configuration.Tls.Proxy.Certificates);
        Assert.Empty(configuration.Tls.Proxy.Keys);
        Assert.Empty(configuration.Tls.Admin.Certificates);
        Assert.Empty(configuration.Tls.Admin.Keys);
        Assert.Empty(configuration.Tls.AdminGui.Certificates);
        Assert.Empty(configuration.Tls.AdminGui.Keys);
        Assert.Empty(configuration.Tls.Status.Certificates);
        Assert.Empty(configuration.Tls.Status.Keys);
        Assert.False(configuration.Values.ContainsKey("privileged_agent"));
        Assert.True(configuration.Flag("dedicated_config_processing"));
        Assert.False(configuration.Proxy.AllowDebugHeader);
    }

    [Fact]
    public void Load_GivenFile_TakesPrecedenceOverDefaults()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath);

        Assert.Equal("on", configuration.Text("nginx_main_daemon"));
        Assert.Equal(["off"], configuration.List("admin_gui_listen"));
        Assert.Equal("woodrun woodrun", configuration.Text("nginx_main_user"));
        Assert.Equal("1", configuration.Text("nginx_main_worker_processes"));
        Assert.Equal(["127.0.0.1:9001"], configuration.List("admin_listen"));
        Assert.Equal(["0.0.0.0:9000", "0.0.0.0:9443 http2 ssl", "0.0.0.0:9002 http2"], configuration.List("proxy_listen"));
    }

    [Fact]
    public void Load_GivenFile_PreservesDefaultsItDoesNotSet()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath);

        Assert.NotNull(configuration.Text("lua_package_path"));
    }

    [Fact]
    public void Load_CustomValues_HaveTheHighestPrecedence()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath, new()
        {
            ["admin_listen"] = "127.0.0.1:9001",
            ["nginx_main_worker_processes"] = "auto",
        });

        Assert.Equal("on", configuration.Text("nginx_main_daemon"));
        Assert.Equal("woodrun woodrun", configuration.Text("nginx_main_user"));
        Assert.Equal("auto", configuration.Text("nginx_main_worker_processes"));
        Assert.Equal(["127.0.0.1:9001"], configuration.List("admin_listen"));
        Assert.Equal(["0.0.0.0:9000", "0.0.0.0:9443 http2 ssl", "0.0.0.0:9002 http2"], configuration.List("proxy_listen"));
    }

    [Fact]
    public void Load_StripsExtraneousProperties()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["stub_property"] = "leave me alone" });

        Assert.False(configuration.Values.ContainsKey("stub_property"));
    }

    [Fact]
    public void Load_ReturnsTheBundledPlugins()
    {
        var configuration = TestConfiguration.LoadValid();

        Assert.Equal(Properties.KnownNames.BundledPlugins.Order(), configuration.LoadedPlugins.Order());
    }

    [Fact]
    public void Load_LoadsCustomPlugins()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["plugins"] = "hello-world,my-plugin" });

        Assert.Contains("hello-world", configuration.LoadedPlugins);
        Assert.Contains("my-plugin", configuration.LoadedPlugins);
    }

    [Fact]
    public void Load_MergesPluginsAndCustomPlugins()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["plugins"] = "foo, bar" });

        Assert.Equal(2, configuration.LoadedPlugins.Count);
        Assert.Contains("foo", configuration.LoadedPlugins);
        Assert.Contains("bar", configuration.LoadedPlugins);
    }

    [Fact]
    public void Load_CustomValues_KeepEscapedOctothorpes()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["pg_password"] = @"!abCDefGHijKL4\#1MN2OP3" });

        Assert.Equal(@"!abCDefGHijKL4\#1MN2OP3", configuration.Database.Postgres.Password);
    }

    [Fact]
    public void Load_LoadsCustomPluginsSurroundedBySpaces()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["plugins"] = " hello-world ,   another-one  " });

        Assert.Contains("hello-world", configuration.LoadedPlugins);
        Assert.Contains("another-one", configuration.LoadedPlugins);
    }
}
