using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.StandardWebhooks;

namespace WoodRun.Plugins.Transform.Tests.StandardWebhooks;

public sealed class StandardWebhooksSchemaTests
{
    private static readonly StandardWebhooksDefinition _definition = new();

    [Fact(DisplayName = "standard-webhooks: (schema) accepts a valid config")]
    public void Accepts_valid_config()
    {
        var result = PluginConfigValidator.Validate(_definition, """{"secret_v1":"abc123","tolerance_second":300}""");

        Assert.Null(result.Errors);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Registers_with_reference_priority_and_name()
    {
        Assert.Equal("standard-webhooks", _definition.Name);
        Assert.Equal(760, _definition.Priority);
        Assert.Empty(_definition.Entities);
    }

    [Fact]
    public void Rejects_consumer_scope()
    {
        var result = PluginConfigValidator.Validate(_definition, """{"secret_v1":"abc123"}""", """{"consumer":{"id":"0b7a9c3e-5d1f-4e2a-8b6c-9d0e1f2a3b4c"}}""");

        Assert.False(result.IsValid);
        Assert.NotNull(result.Errors!.ToJson()["consumer"]);
    }
}
