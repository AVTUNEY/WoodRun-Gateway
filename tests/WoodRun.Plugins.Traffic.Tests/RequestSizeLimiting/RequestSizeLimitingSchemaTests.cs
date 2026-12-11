using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.RequestSizeLimiting;

namespace WoodRun.Plugins.Traffic.Tests.RequestSizeLimiting;

public sealed class RequestSizeLimitingSchemaTests
{
    private static readonly RequestSizeLimitingDefinition _definition = new();

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal(128, config["allowed_payload_size"]!.GetValue<double>());
        Assert.Equal("megabytes", config["size_unit"]!.GetValue<string>());
        Assert.False(config["require_content_length"]!.GetValue<bool>());
    }

    [Fact]
    public void Size_unit_must_be_known() =>
        Assert.Equal("expected one of: megabytes, kilobytes, bytes", PluginConfigValidator.Validate(_definition, """{"size_unit":"gigabytes"}""").ConfigError("size_unit")!.GetValue<string>());

    [Fact]
    public void Allowed_size_must_be_an_integer() =>
        Assert.Equal("expected an integer", PluginConfigValidator.Validate(_definition, """{"allowed_payload_size":1.5}""").ConfigError("allowed_payload_size")!.GetValue<string>());
}
