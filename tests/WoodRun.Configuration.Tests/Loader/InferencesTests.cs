using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Loader;

public sealed class InferencesTests
{
    [Fact]
    public void Load_InfersBooleans()
    {
        var configuration = TestConfiguration.LoadValid();

        Assert.Equal("on", configuration.Text("nginx_main_daemon"));
        Assert.Equal(256, configuration.Number("lua_socket_pool_size"));
        Assert.True(configuration.Runtime.AnonymousReports);
        Assert.False(configuration.Database.Postgres.Ssl);
        Assert.False(configuration.Database.Postgres.SslVerify);

        Assert.True(TestConfiguration.LoadValid(overrides: new() { ["pg_ssl"] = true }).Database.Postgres.Ssl);
        Assert.True(TestConfiguration.LoadValid(overrides: new() { ["pg_ssl"] = "on" }).Database.Postgres.Ssl);
        Assert.True(TestConfiguration.LoadValid(overrides: new() { ["pg_ssl"] = "true" }).Database.Postgres.Ssl);
    }

    [Fact]
    public void Load_InfersArrays()
    {
        var configuration = TestConfiguration.LoadValid();

        Assert.Equal(["bundled"], configuration.Plugins);
        Assert.Equal(["LAST", "SRV", "A", "CNAME"], configuration.Dns.Order);
        Assert.Equal(["A", "SRV"], configuration.Dns.ResolverFamily);
    }

    [Fact]
    public void Load_TrimsArrayValues()
    {
        var configuration = TestConfiguration.LoadValid(TestConfiguration.ToStripPath);

        Assert.Equal(["foobar", "hello-world", "bundled"], configuration.Plugins);
    }

    [Fact]
    public void Load_InfersNginxBooleans()
    {
        Assert.Equal("on", TestConfiguration.LoadValid(overrides: new() { ["nginx_main_daemon"] = true }).Text("nginx_main_daemon"));
        Assert.Equal("off", TestConfiguration.LoadValid(overrides: new() { ["nginx_main_daemon"] = false }).Text("nginx_main_daemon"));
        Assert.Equal("off", TestConfiguration.LoadValid(overrides: new() { ["nginx_main_daemon"] = "off" }).Text("nginx_main_daemon"));
    }
}
