using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.WoodRunSpecific;

public sealed class IgnoredPropertiesTests
{
    [Fact]
    public void Load_DoesNotWarn_WhenOnlyDefaultsAreUsed()
    {
        var configuration = TestConfiguration.LoadValid();

        Assert.Empty(configuration.Warnings);
    }

    [Fact]
    public void Load_WarnsAboutNginxSpecificPropertiesFromTheFile()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath);

        Assert.Contains("ignored: nginx_worker_processes (nginx-specific)", configuration.Warnings);
        Assert.Contains("ignored: nginx_main_worker_rlimit_nofile (nginx-specific)", configuration.Warnings);
        Assert.Contains("ignored: nginx_events_worker_connections (nginx-specific)", configuration.Warnings);
        Assert.Contains("ignored: lua_package_path (nginx-specific)", configuration.Warnings);
        Assert.Contains("ignored: untrusted_lua (nginx-specific)", configuration.Warnings);
        Assert.Contains("ignored: dedicated_config_processing (nginx-specific)", configuration.Warnings);
    }

    [Fact]
    public void Load_KeepsIgnoredValues()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath);

        Assert.Equal("4096", configuration.Text("nginx_main_worker_rlimit_nofile"));
        Assert.True(configuration.HasDirective("nginx_main_directives", "worker_rlimit_nofile", "4096"));
    }

    [Fact]
    public void Load_WarnsAboutUnsupportedFeatures()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new()
        {
            ["wasm"] = "on",
            ["pluginserver_names"] = "gopher",
            ["pluginserver_gopher_query_cmd"] = "gopher -dump",
        });

        Assert.Contains("ignored: wasm (not supported)", configuration.Warnings);
        Assert.Contains("ignored: pluginserver_names (not supported)", configuration.Warnings);
        Assert.Contains("ignored: pluginserver_gopher_query_cmd (not supported)", configuration.Warnings);
    }

    [Fact]
    public void Load_DropsUnknownPropertiesSilently()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["not_a_property"] = "value" });

        Assert.False(configuration.Values.ContainsKey("not_a_property"));
        Assert.Empty(configuration.Warnings);
    }

    [Fact]
    public void Load_WarnsWhenRpcSyncIsEnabledWithoutRpc()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["cluster_rpc_sync"] = "on" });

        Assert.False(configuration.Cluster.RpcSync);
        Assert.Contains("Cluster rpc sync has been forcibly disabled, please enable cluster RPC.", configuration.Warnings);
    }

    [Fact]
    public void Load_DerivesTheClusterTunnelFromAnHttpsProxy()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new()
        {
            ["role"] = "data_plane",
            ["database"] = "off",
            ["cluster_cert"] = TestConfiguration.ClusteringCertificate,
            ["cluster_cert_key"] = TestConfiguration.ClusteringKey,
            ["cluster_use_proxy"] = "on",
            ["proxy_server"] = "https://proxy.test",
        });

        Assert.Equal("proxy.test:443", configuration.Cluster.SslTunnel);
    }
}
