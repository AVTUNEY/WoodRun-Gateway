using WoodRun.Plugins.Logging.TcpLog;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Logging.Tests.TcpLog;

public sealed class TcpLogSchemaTests
{
    private static readonly TcpLogDefinition _definition = new();

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"host":"127.0.0.1","port":35001}""").Entity!["config"]!;

        Assert.Equal(10000, config["timeout"]!.GetValue<double>());
        Assert.Equal(60000, config["keepalive"]!.GetValue<double>());
        Assert.False(config["tls"]!.GetValue<bool>());
        Assert.Null(config["tls_sni"]);
        Assert.Null(config["custom_fields_by_lua"]);
    }

    [Theory]
    [InlineData("""{"port":35001}""", "host")]
    [InlineData("""{"host":"127.0.0.1"}""", "port")]
    public void Requires_host_and_port(string config, string field) =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, config).ConfigError(field)!.GetValue<string>());

    [Fact]
    public void Rejects_a_port_out_of_range() =>
        Assert.Equal("value should be between 0 and 65535", PluginConfigValidator.Validate(_definition, """{"host":"127.0.0.1","port":70000}""").ConfigError("port")!.GetValue<string>());

    [Fact]
    public void Rejects_an_invalid_host() =>
        Assert.False(PluginConfigValidator.Validate(_definition, """{"host":"not a host","port":35001}""").IsValid);

    [Fact]
    public void Accepts_tls_with_sni()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"host":"logs.test","port":35001,"tls":true,"tls_sni":"logs.test","timeout":5,"keepalive":7}""").Entity!["config"]!;

        Assert.True(config["tls"]!.GetValue<bool>());
        Assert.Equal("logs.test", config["tls_sni"]!.GetValue<string>());
        Assert.Equal(5, config["timeout"]!.GetValue<double>());
        Assert.Equal(7, config["keepalive"]!.GetValue<double>());
    }

    [Fact]
    public void Rejects_a_null_tls() =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, """{"host":"127.0.0.1","port":35001,"tls":null}""").ConfigError("tls")!.GetValue<string>());
}
