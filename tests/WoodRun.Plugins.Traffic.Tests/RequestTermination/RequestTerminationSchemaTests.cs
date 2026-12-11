using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.RequestTermination;

namespace WoodRun.Plugins.Traffic.Tests.RequestTermination;

public sealed class RequestTerminationSchemaTests
{
    private static readonly RequestTerminationDefinition _definition = new();

    [Theory(DisplayName = "Plugin: request-termination (schema) accepts")]
    [InlineData("""{"status_code":404}""")]
    [InlineData("""{"message":"Not found"}""")]
    [InlineData("""{"content_type":"text/html","body":"<body><h1>Not found</h1>"}""")]
    [InlineData("""{"body":"<body><h1>Not found</h1>"}""")]
    [InlineData("""{"echo":true,"trigger":"header_name"}""")]
    public void Accepts_valid_configs(string config) =>
        Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid);

    [Theory(DisplayName = "Plugin: request-termination (schema) status_code errors")]
    [InlineData("""{"status_code":"abcd"}""", "expected an integer")]
    [InlineData("""{"status_code":null}""", "required field missing")]
    [InlineData("""{"status_code":99}""", "value should be between 100 and 599")]
    [InlineData("""{"status_code":600}""", "value should be between 100 and 599")]
    public void Rejects_bad_status_codes(string config, string expected) =>
        Assert.Equal(expected, PluginConfigValidator.Validate(_definition, config).ConfigError("status_code")!.GetValue<string>());

    [Theory(DisplayName = "Plugin: request-termination (schema) config errors")]
    [InlineData("""{"message":"error","body":"test"}""", "message cannot be used with content_type or body")]
    [InlineData("""{"message":"error","content_type":"text/html","body":"test"}""", "message cannot be used with content_type or body")]
    [InlineData("""{"message":"error","content_type":"text/html"}""", "message cannot be used with content_type or body")]
    [InlineData("""{"content_type":"text/html"}""", "content_type requires a body")]
    [InlineData("""{"echo":true,"content_type":"text/html","body":"<body><h1>Not found</h1>"}""", "echo cannot be used with content_type and body")]
    public void Rejects_conflicting_fields(string config, string expected) =>
        Assert.Equal(expected, PluginConfigValidator.Validate(_definition, config).ConfigError()!.GetValue<string>());

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal(503, config["status_code"]!.GetValue<double>());
        Assert.False(config["echo"]!.GetValue<bool>());
    }
}
