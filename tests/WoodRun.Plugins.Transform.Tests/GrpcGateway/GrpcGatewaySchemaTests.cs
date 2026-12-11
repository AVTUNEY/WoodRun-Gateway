using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.GrpcGateway;

namespace WoodRun.Plugins.Transform.Tests.GrpcGateway;

public sealed class GrpcGatewaySchemaTests
{
    private static readonly GrpcGatewayDefinition _definition = new();

    [Fact]
    public void Accepts_a_config_without_proto() => Assert.True(PluginConfigValidator.Validate(_definition, "{}").IsValid);

    [Fact]
    public void Requires_the_proto_to_be_a_string() =>
        Assert.Equal("expected a string", PluginConfigValidator.Validate(_definition, """{"proto":1}""").ConfigError("proto")!.GetValue<string>());

    [Fact]
    public void Runs_with_the_reference_priority() => Assert.Equal(998, _definition.Priority);
}
