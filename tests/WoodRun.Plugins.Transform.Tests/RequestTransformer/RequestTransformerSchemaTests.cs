using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.RequestTransformer;

namespace WoodRun.Plugins.Transform.Tests.RequestTransformer;

public sealed class RequestTransformerSchemaTests
{
    private static readonly RequestTransformerDefinition _definition = new();

    [Fact(DisplayName = "Plugin: request-transformer(schema) validates http_method")]
    public void Accepts_http_method() =>
        Assert.True(PluginConfigValidator.Validate(_definition, """{"http_method":"GET"}""").IsValid);

    [Fact(DisplayName = "Plugin: request-transformer(schema) errors invalid http_method")]
    public void Rejects_invalid_http_method() =>
        Assert.Equal("invalid value: HELLO!", PluginConfigValidator.Validate(_definition, """{"http_method":"HELLO!"}""").ConfigError("http_method")!.GetValue<string>());

    [Theory(DisplayName = "Plugin: request-transformer(schema) validates template values")]
    [InlineData("""["uri_param1:$(uri_captures.user1)","uri_param2:$(uri_captures.user2)"]""")]
    [InlineData("""["uri_param1:$(uri_captures.user1)","uri_param2:value"]""")]
    [InlineData("""["p:$(headers[\"x-a\"] or query_params.b or 'none')"]""")]
    public void Accepts_template_values(string querystring) =>
        Assert.True(PluginConfigValidator.Validate(_definition, "{\"add\":{\"querystring\":" + querystring + "}}").IsValid);

    [Fact(DisplayName = "Plugin: request-transformer(schema) error for missing value")]
    public void Rejects_missing_values() =>
        Assert.Equal("key 'uri_param2' has no value", PluginConfigValidator.Validate(_definition, """{"add":{"querystring":["uri_param2:"]}}""").ConfigError("add")!["querystring"]![0]!.GetValue<string>());

    [Fact(DisplayName = "Plugin: request-transformer(schema) error for malformed regex pattern in value")]
    public void Rejects_malformed_templates() =>
        Assert.StartsWith("value '$(uri_captures user2)' is not in supported format, error:", PluginConfigValidator.Validate(_definition, """{"add":{"querystring":["uri_param2:$(uri_captures user2)"]}}""").ConfigError("add")!["querystring"]![0]!.GetValue<string>(), StringComparison.Ordinal);

    [Theory]
    [InlineData("""{"add":{"headers":["no-colon"]}}""", "add", "invalid value: no-colon")]
    [InlineData("""{"add":{"headers":["bad header:v"]}}""", "add", "'bad header' is not a valid header")]
    [InlineData("""{"rename":{"headers":["a:bad header"]}}""", "rename", "'bad header' is not a valid header")]
    [InlineData("""{"remove":{"headers":["bad header"]}}""", "remove", "'bad header' is not a valid header")]
    public void Validates_header_entries(string config, string operation, string expected) =>
        Assert.Equal(expected, PluginConfigValidator.Validate(_definition, config).ConfigError(operation)!["headers"]![0]!.GetValue<string>());

    [Fact]
    public void Fills_empty_lists()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("[]", config["add"]!["headers"]!.ToJsonString());
        Assert.Equal("[]", config["remove"]!["querystring"]!.ToJsonString());
    }
}
