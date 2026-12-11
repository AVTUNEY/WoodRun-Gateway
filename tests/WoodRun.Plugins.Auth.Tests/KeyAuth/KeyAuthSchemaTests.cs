using WoodRun.Plugins.Auth.KeyAuth;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Auth.Tests.KeyAuth;

public sealed class KeyAuthSchemaTests
{
    private static readonly KeyAuthDefinition _definition = new();

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("""["apikey"]""", config["key_names"]!.ToJsonString());
        Assert.True(config["key_in_header"]!.GetValue<bool>());
        Assert.True(config["key_in_query"]!.GetValue<bool>());
        Assert.False(config["key_in_body"]!.GetValue<bool>());
        Assert.True(config["run_on_preflight"]!.GetValue<bool>());
        Assert.False(config["hide_credentials"]!.GetValue<bool>());
    }

    [Fact(DisplayName = "key_names must be valid header names")]
    public void Key_names_must_be_header_names() =>
        Assert.Equal("bad header name 'with space', allowed characters are A-Z, a-z, 0-9, '_', and '-'",
            PluginConfigValidator.Validate(_definition, """{"key_names":["with space"]}""").ConfigError("key_names")![0]!.GetValue<string>());

    [Fact]
    public void Refuses_a_consumer() =>
        Assert.False(PluginConfigValidator.Validate(_definition, "{}", """{"consumer":{"id":"a3ad71a8-6685-4b03-a101-980a953544f6"}}""").IsValid);

    [Fact]
    public void Declares_the_credential_entity()
    {
        var entity = Assert.Single(_definition.Entities);

        Assert.Equal("keyauth_credentials", entity.Name);
        Assert.Equal("key", entity.EndpointKey);
        Assert.True(entity.Ttl);
    }
}
