using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Loader;

public sealed class PrefixAndOriginTests
{
    [Fact]
    public void Load_AttachesPrefixPaths()
    {
        var configuration = TestConfiguration.LoadValid();

        Assert.Equal("/usr/local/woodrun", configuration.Prefix);
        Assert.Equal("/usr/local/woodrun/.woodrun_env", configuration.Text("woodrun_env"));
        Assert.Equal("/usr/local/woodrun/ssl/woodrun-default.crt", configuration.Text("ssl_cert_default"));
        Assert.Equal("/usr/local/woodrun/ssl/woodrun-default.key", configuration.Text("ssl_cert_key_default"));
        Assert.Equal("/usr/local/woodrun/ssl/admin-woodrun-default.crt", configuration.Text("admin_ssl_cert_default"));
        Assert.Equal("/usr/local/woodrun/ssl/admin-woodrun-default.key", configuration.Text("admin_ssl_cert_key_default"));
        Assert.Equal("/usr/local/woodrun/ssl/admin-gui-woodrun-default.crt", configuration.Text("admin_gui_ssl_cert_default"));
        Assert.Equal("/usr/local/woodrun/ssl/admin-gui-woodrun-default.key", configuration.Text("admin_gui_ssl_cert_key_default"));
        Assert.Equal("/usr/local/woodrun/ssl/status-woodrun-default.crt", configuration.Text("status_ssl_cert_default"));
        Assert.Equal("/usr/local/woodrun/ssl/status-woodrun-default.key", configuration.Text("status_ssl_cert_key_default"));
    }

    [Fact]
    public void Load_PopulatesAdminGuiOrigin()
    {
        Assert.Null(TestConfiguration.LoadValid(overrides: []).AdminGui.Origins);

        Assert.Equal(["http://localhost:8002"], Origins("http://localhost:8002"));
        Assert.Equal(["https://localhost:8002"], Origins("https://localhost:8002"));
        Assert.Equal(["http://localhost:8002"], Origins("http://localhost:8002/manager"));
        Assert.Equal(["http://localhost:8002", "https://localhost:8445"], Origins("http://localhost:8002/manager, https://localhost:8445/manager"));
    }

    private static string[] Origins(string adminGuiUrl)
    {
        var result = TestConfiguration.Load(overrides: new() { ["admin_gui_url"] = adminGuiUrl });
        Assert.Empty(result.Errors);
        Assert.True(result.IsSuccess);
        return [.. result.Configuration.AdminGui.Origins!.Value];
    }
}
