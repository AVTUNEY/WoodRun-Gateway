using WoodRun.Plugins.Observability.Zipkin;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinSchemaTests
{
    private static readonly ZipkinDefinition _definition = new();

    [Fact(DisplayName = "Plugin: Zipkin (schema) rejects repeated tags")]
    public void Rejects_repeated_tags()
    {
        var result = PluginConfigValidator.Validate(_definition, """
            {"http_endpoint":"http://example.dev","static_tags":[{"name":"foo","value":"bar"},{"name":"foo","value":"baz"}]}
            """);

        Assert.False(result.IsValid);
        Assert.Equal("""{"static_tags":"repeated tags are not allowed: foo"}""", result.ConfigError()!.ToJsonString());
    }

    [Fact]
    public void Rejects_protected_static_tag_names()
    {
        var result = PluginConfigValidator.Validate(_definition, """{"static_tags":[{"name":"woodrun.node.id","value":"x"}]}""");

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("woodrun", config["local_service_name"]!.GetValue<string>());
        Assert.Equal(0.001, config["sample_ratio"]!.GetValue<double>());
        Assert.Equal(16, config["traceid_byte_count"]!.GetValue<double>());
        Assert.Equal("Zipkin-Tags", config["tags_header"]!.GetValue<string>());
        Assert.Equal(2000, config["connect_timeout"]!.GetValue<double>());
        Assert.Equal("annotations", config["phase_duration_flavor"]!.GetValue<string>());
        Assert.Equal("b3", config["propagation"]!["default_format"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("""{"traceid_byte_count":12}""")]
    [InlineData("""{"sample_ratio":2}""")]
    [InlineData("""{"http_span_name":"path"}""")]
    [InlineData("""{"phase_duration_flavor":"logs"}""")]
    [InlineData("""{"header_type":"zipkin"}""")]
    public void Rejects_invalid_values(string config) =>
        Assert.False(PluginConfigValidator.Validate(_definition, config).IsValid);
}
