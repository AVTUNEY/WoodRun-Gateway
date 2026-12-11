using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.GrpcWeb;

namespace WoodRun.Plugins.Transform.Tests.GrpcWeb;

public sealed class GrpcWebSchemaTests
{
    private static readonly GrpcWebDefinition _definition = new();

    [Fact]
    public void Fills_the_allow_origin_default()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("*", config["allow_origin_header"]!.GetValue<string>());
        Assert.Null(config["proto"]);
        Assert.Null(config["pass_stripped_path"]);
    }

    [Fact]
    public void Requires_pass_stripped_path_to_be_a_boolean() =>
        Assert.Equal("expected a boolean", PluginConfigValidator.Validate(_definition, """{"pass_stripped_path":"yes"}""").ConfigError("pass_stripped_path")!.GetValue<string>());

    [Fact]
    public void Runs_with_the_reference_priority() => Assert.Equal(3, _definition.Priority);
}
