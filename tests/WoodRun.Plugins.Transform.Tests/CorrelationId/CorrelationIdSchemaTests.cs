using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.CorrelationId;

namespace WoodRun.Plugins.Transform.Tests.CorrelationId;

public sealed class CorrelationIdSchemaTests
{
    private static readonly CorrelationIdDefinition _definition = new();

    [Fact(DisplayName = "Schema: correlation-id requried field must be included")]
    public void Generator_is_required() =>
        Assert.Equal("required field missing", PluginConfigValidator.Validate(_definition, """{"generator":null}""").ConfigError("generator")!.GetValue<string>());

    [Fact]
    public void Generator_must_be_known() =>
        Assert.Equal("expected one of: uuid, uuid#counter, tracker", PluginConfigValidator.Validate(_definition, """{"generator":"random"}""").ConfigError("generator")!.GetValue<string>());

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("WoodRun-Request-ID", config["header_name"]!.GetValue<string>());
        Assert.Equal("uuid#counter", config["generator"]!.GetValue<string>());
        Assert.False(config["echo_downstream"]!.GetValue<bool>());
    }
}
