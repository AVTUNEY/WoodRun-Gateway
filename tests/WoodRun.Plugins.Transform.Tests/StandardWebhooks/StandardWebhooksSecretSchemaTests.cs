using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.StandardWebhooks;

namespace WoodRun.Plugins.Transform.Tests.StandardWebhooks;

public sealed class StandardWebhooksSecretSchemaTests
{
    private static readonly StandardWebhooksDefinition _definition = new();

    [Fact(DisplayName = "standard-webhooks: (schema) secret must be set")]
    public void Must_be_set() =>
        AssertOnlyError("""{"tolerance_second":300}""", "required field missing");

    [Fact(DisplayName = "standard-webhooks: (schema) secret is not nullable")]
    public void Is_not_nullable() =>
        AssertOnlyError("""{"secret_v1":null,"tolerance_second":300}""", "required field missing");

    [Fact(DisplayName = "standard-webhooks: (schema) secret must be a string")]
    public void Must_be_a_string() =>
        AssertOnlyError("""{"secret_v1":123,"tolerance_second":300}""", "expected a string");

    private static void AssertOnlyError(string config, string expected)
    {
        var result = PluginConfigValidator.Validate(_definition, config);

        Assert.False(result.IsValid);
        Assert.Equal($$"""{"secret_v1":"{{expected}}"}""", RawJson.Of(result.ConfigError()));
    }
}
