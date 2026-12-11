using WoodRun.Plugins.Auth.HmacAuth;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthSchemaTests
{
    private static readonly HmacAuthDefinition _definition = new();

    [Fact(DisplayName = "Plugin: hmac-auth (schema) accepts empty config")]
    public void Accepts_empty_config()
    {
        var validation = PluginConfigValidator.Validate(_definition, "{}");

        Assert.True(validation.IsValid);
        Assert.Null(validation.Errors);
    }

    [Fact(DisplayName = "Plugin: hmac-auth (schema) accepts correct clock skew")]
    public void Accepts_correct_clock_skew()
    {
        var validation = PluginConfigValidator.Validate(_definition, """{"clock_skew":10}""");

        Assert.True(validation.IsValid);
        Assert.Null(validation.Errors);
    }

    [Fact(DisplayName = "Plugin: hmac-auth (schema) errors with negative clock skew")]
    public void Errors_with_negative_clock_skew()
    {
        var validation = PluginConfigValidator.Validate(_definition, """{"clock_skew":-10}""");

        Assert.False(validation.IsValid);
        Assert.Equal("value must be greater than 0", validation.ConfigError("clock_skew")!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: hmac-auth (schema) errors with wrong algorithm")]
    public void Errors_with_wrong_algorithm()
    {
        var validation = PluginConfigValidator.Validate(_definition, """{"algorithms":["sha1024"]}""");

        Assert.False(validation.IsValid);
        Assert.Equal("expected one of: hmac-sha1, hmac-sha256, hmac-sha384, hmac-sha512", validation.ConfigError("algorithms")![0]!.GetValue<string>());
    }

    [Fact]
    public void Fills_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.False(config["hide_credentials"]!.GetValue<bool>());
        Assert.Equal(300, config["clock_skew"]!.GetValue<double>());
        Assert.False(config["validate_request_body"]!.GetValue<bool>());
        Assert.Equal("[]", config["enforce_headers"]!.ToJsonString());
        Assert.Equal("""["hmac-sha1","hmac-sha256","hmac-sha384","hmac-sha512"]""", config["algorithms"]!.ToJsonString());
        Assert.Null(config["anonymous"]);
        Assert.Null(config["realm"]);
    }

    [Fact]
    public void Refuses_a_consumer() =>
        Assert.False(PluginConfigValidator.Validate(_definition, "{}", """{"consumer":{"id":"a3ad71a8-6685-4b03-a101-980a953544f6"}}""").IsValid);

    [Fact]
    public void Declares_the_credential_entity()
    {
        var entity = Assert.Single(_definition.Entities);

        Assert.Equal("hmacauth_credentials", entity.Name);
        Assert.Equal("username", entity.EndpointKey);
        Assert.Equal(["username"], entity.CacheKey);
        Assert.Equal("hmac-auths", entity.AdminApiName);
        Assert.Equal("hmac-auth", entity.AdminApiNestedName);
        Assert.False(entity.Ttl);
        Assert.Equal(1030, _definition.Priority);
    }
}
