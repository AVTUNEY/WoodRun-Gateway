using WoodRun.Plugins.Logging.Loggly;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Logging.Tests.Loggly;

public sealed class LogglySchemaTests
{
    private static readonly LogglyDefinition _definition = new();

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"key":"123456789"}""").Entity!["config"]!;

        Assert.Equal("logs-01.loggly.com", config["host"]!.GetValue<string>());
        Assert.Equal(514, config["port"]!.GetValue<double>());
        Assert.Equal("""["woodrun"]""", config["tags"]!.ToJsonString());
        Assert.Equal("info", config["log_level"]!.GetValue<string>());
        Assert.Equal("info", config["successful_severity"]!.GetValue<string>());
        Assert.Equal("info", config["client_errors_severity"]!.GetValue<string>());
        Assert.Equal("info", config["server_errors_severity"]!.GetValue<string>());
        Assert.Equal(10000, config["timeout"]!.GetValue<double>());
    }

    [Fact]
    public void Requires_a_key() =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, "{}").ConfigError("key")!.GetValue<string>());

    [Theory]
    [InlineData("log_level")]
    [InlineData("successful_severity")]
    [InlineData("client_errors_severity")]
    [InlineData("server_errors_severity")]
    public void Severities_are_one_of_the_syslog_levels(string field) =>
        Assert.Equal(
            "expected one of: debug, info, notice, warning, err, crit, alert, emerg",
            PluginConfigValidator.Validate(_definition, $$"""{"key":"k","{{field}}":"warn"}""").ConfigError(field)!.GetValue<string>());

    [Fact]
    public void Severities_are_optional() =>
        Assert.True(PluginConfigValidator.Validate(_definition, """{"key":"k","log_level":null}""").IsValid);

    [Fact]
    public void Tags_are_a_set_of_strings()
    {
        Assert.Equal("""["a","b"]""", PluginConfigValidator.Validate(_definition, """{"key":"k","tags":["a","b"]}""").Entity!["config"]!["tags"]!.ToJsonString());
        Assert.Equal("""["a"]""", PluginConfigValidator.Validate(_definition, """{"key":"k","tags":["a","a"]}""").Entity!["config"]!["tags"]!.ToJsonString());
        Assert.False(PluginConfigValidator.Validate(_definition, """{"key":"k","tags":[1]}""").IsValid);
    }
}
