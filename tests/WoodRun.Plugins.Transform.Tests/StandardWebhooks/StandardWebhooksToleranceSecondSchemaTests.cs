using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.StandardWebhooks;

namespace WoodRun.Plugins.Transform.Tests.StandardWebhooks;

public sealed class StandardWebhooksToleranceSecondSchemaTests
{
    private static readonly StandardWebhooksDefinition _definition = new();

    [Fact(DisplayName = "standard-webhooks: (schema) tolerance_second gets a default")]
    public void Gets_a_default()
    {
        var result = PluginConfigValidator.Validate(_definition, """{"secret_v1":"abc123"}""");

        Assert.Null(result.Errors);
        Assert.Equal("""{"secret_v1":"abc123","tolerance_second":300}""", RawJson.Of(result.Entity!["config"]));
    }

    [Fact(DisplayName = "standard-webhooks: (schema) tolerance_second is not nullable")]
    public void Is_not_nullable() =>
        AssertOnlyError("""{"secret_v1":"abc123","tolerance_second":null}""", "required field missing");

    [Fact(DisplayName = "standard-webhooks: (schema) tolerance_second must be an integer")]
    public void Must_be_an_integer() =>
        AssertOnlyError("""{"secret_v1":"abc123","tolerance_second":5.67}""", "expected an integer");

    [Fact(DisplayName = "standard-webhooks: (schema) tolerance_second must be >= 0")]
    public void Must_not_be_negative() =>
        AssertOnlyError("""{"secret_v1":"abc123","tolerance_second":-1}""", "value must be greater than -1");

    [Fact]
    public void Accepts_zero() =>
        Assert.True(PluginConfigValidator.Validate(_definition, """{"secret_v1":"abc123","tolerance_second":0}""").IsValid);

    private static void AssertOnlyError(string config, string expected)
    {
        var result = PluginConfigValidator.Validate(_definition, config);

        Assert.False(result.IsValid);
        Assert.Equal($$"""{"tolerance_second":"{{expected}}"}""", RawJson.Of(result.ConfigError()));
    }
}
