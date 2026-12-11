using WoodRun.Plugins.Logging.Syslog;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Logging.Tests.Syslog;

public sealed class SyslogSchemaTests
{
    private const string SeverityChoices = "expected one of: debug, info, notice, warning, err, crit, alert, emerg";

    private static readonly SyslogDefinition _definition = new();

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("info", config["log_level"]!.GetValue<string>());
        Assert.Equal("info", config["successful_severity"]!.GetValue<string>());
        Assert.Equal("info", config["client_errors_severity"]!.GetValue<string>());
        Assert.Equal("info", config["server_errors_severity"]!.GetValue<string>());
        Assert.Equal("user", config["facility"]!.GetValue<string>());
        Assert.Null(config["custom_fields_by_lua"]);
    }

    [Theory]
    [InlineData("log_level")]
    [InlineData("successful_severity")]
    [InlineData("client_errors_severity")]
    [InlineData("server_errors_severity")]
    public void Severities_are_one_of_the_syslog_levels(string field) =>
        Assert.Equal(SeverityChoices, PluginConfigValidator.Validate(_definition, $$"""{"{{field}}":"error"}""").ConfigError(field)!.GetValue<string>());

    [Theory]
    [InlineData("log_level")]
    [InlineData("facility")]
    public void Required_fields_cannot_be_null(string field) =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, $$"""{"{{field}}":null}""").ConfigError(field)!.GetValue<string>());

    [Theory]
    [InlineData("auth")]
    [InlineData("authpriv")]
    [InlineData("cron")]
    [InlineData("daemon")]
    [InlineData("ftp")]
    [InlineData("kern")]
    [InlineData("lpr")]
    [InlineData("mail")]
    [InlineData("news")]
    [InlineData("syslog")]
    [InlineData("user")]
    [InlineData("uucp")]
    [InlineData("local0")]
    [InlineData("local7")]
    public void Accepts_facilities(string facility) =>
        Assert.True(PluginConfigValidator.Validate(_definition, $$"""{"facility":"{{facility}}"}""").IsValid);

    [Fact]
    public void Rejects_unknown_facilities() =>
        Assert.Equal(
            "expected one of: auth, authpriv, cron, daemon, ftp, kern, lpr, mail, news, syslog, user, uucp, local0, local1, local2, local3, local4, local5, local6, local7",
            PluginConfigValidator.Validate(_definition, """{"facility":"local8"}""").ConfigError("facility")!.GetValue<string>());
}
