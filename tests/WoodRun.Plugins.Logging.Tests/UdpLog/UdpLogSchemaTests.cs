using WoodRun.Plugins.Logging.UdpLog;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Logging.Tests.UdpLog;

public sealed class UdpLogSchemaTests
{
    private static readonly UdpLogDefinition _definition = new();

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"host":"127.0.0.1","port":35001}""").Entity!["config"]!;

        Assert.Equal(10000, config["timeout"]!.GetValue<double>());
        Assert.Null(config["custom_fields_by_lua"]);
    }

    [Theory]
    [InlineData("""{"port":35001}""", "host")]
    [InlineData("""{"host":"127.0.0.1"}""", "port")]
    public void Requires_host_and_port(string config, string field) =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, config).ConfigError(field)!.GetValue<string>());

    [Fact]
    public void Rejects_a_port_out_of_range() =>
        Assert.Equal("value should be between 0 and 65535", PluginConfigValidator.Validate(_definition, """{"host":"127.0.0.1","port":-1}""").ConfigError("port")!.GetValue<string>());

    [Fact]
    public void Rejects_a_non_numeric_timeout() =>
        Assert.Equal("expected a number", PluginConfigValidator.Validate(_definition, """{"host":"127.0.0.1","port":35001,"timeout":"soon"}""").ConfigError("timeout")!.GetValue<string>());

    [Fact]
    public void Rejects_unknown_fields() =>
        Assert.Equal("unknown field", PluginConfigValidator.Validate(_definition, """{"host":"127.0.0.1","port":35001,"tls":true}""").ConfigError("tls")!.GetValue<string>());
}
