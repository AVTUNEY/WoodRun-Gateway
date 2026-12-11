using WoodRun.Plugins.Observability.OpenTelemetry;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Observability.Tests.OpenTelemetry;

public sealed class OpenTelemetrySchemaTests
{
    private static readonly OpenTelemetryDefinition _definition = new();

    [Fact(DisplayName = "Plugin: OpenTelemetry (schema) rejects invalid attribute values")]
    public void Rejects_empty_attribute_values() =>
        Assert.Equal(
            "length must be at least 1",
            PluginConfigValidator.Validate(_definition, """{"endpoint":"http://example.dev","resource_attributes":{"foo":""}}""").ConfigError("resource_attributes")!.GetValue<string>());

    [Fact(DisplayName = "Plugin: OpenTelemetry (schema) accepts variable values")]
    public void Accepts_variable_values() =>
        Assert.True(PluginConfigValidator.Validate(_definition, """{"endpoint":"http://example.dev","resource_attributes":{"foo":"$(headers.host)"}}""").IsValid);

    [Fact]
    public void Endpoint_shorthand_sets_traces_endpoint()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"endpoint":"http://example.dev/v1/traces"}""").Entity!["config"]!;

        Assert.Equal("http://example.dev/v1/traces", config["traces_endpoint"]!.GetValue<string>());
        Assert.Null(config["endpoint"]);
    }

    [Fact]
    public void Requires_an_endpoint() =>
        Assert.False(PluginConfigValidator.Validate(_definition, """{"header_type":"w3c"}""").IsValid);

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"logs_endpoint":"http://example.dev/v1/logs"}""").Entity!["config"]!;

        Assert.Equal(200, config["queue"]!["max_batch_size"]!.GetValue<double>());
        Assert.Equal(10000, config["queue"]!["max_entries"]!.GetValue<double>());
        Assert.Equal("w3c", config["propagation"]!["default_format"]!.GetValue<string>());
        Assert.Equal("preserve", config["header_type"]!.GetValue<string>());
        Assert.Equal(1000, config["connect_timeout"]!.GetValue<double>());
    }

    [Theory]
    [InlineData("""{"extract":["b3-single"],"default_format":"w3c"}""")]
    [InlineData("""{"inject":["zipkin"],"default_format":"w3c"}""")]
    [InlineData("""{"default_format":"preserve"}""")]
    [InlineData("""{"clear":["bad header"],"default_format":"w3c"}""")]
    public void Rejects_invalid_propagation(string propagation) =>
        Assert.False(PluginConfigValidator.Validate(_definition, """{"traces_endpoint":"http://example.dev","propagation":""" + propagation + "}").IsValid);
}
