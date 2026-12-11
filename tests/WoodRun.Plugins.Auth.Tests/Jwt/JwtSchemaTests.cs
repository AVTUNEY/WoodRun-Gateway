using WoodRun.Plugins.Auth.Jwt;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Auth.Tests.Jwt;

public sealed class JwtSchemaTests
{
    private static readonly JwtDefinition _definition = new();

    [Fact(DisplayName = "Plugin: jwt (schema) validates 'maximum_expiration'")]
    public void Accepts_maximum_expiration_with_exp() =>
        Assert.True(PluginConfigValidator.Validate(_definition, """{"maximum_expiration":60,"claims_to_verify":["exp","nbf"]}""").IsValid);

    [Theory(DisplayName = "Plugin: jwt (schema) errors when 'maximum_expiration' is negative")]
    [InlineData("""{"maximum_expiration":-1,"claims_to_verify":["exp","nbf"]}""")]
    [InlineData("""{"maximum_expiration":-1,"claims_to_verify":["nbf"]}""")]
    public void Rejects_negative_maximum_expiration(string config) =>
        Assert.Equal("""{"maximum_expiration":"value should be between 0 and 31536000"}""", RawJson.Of(PluginConfigValidator.Validate(_definition, config).ConfigError()));

    [Fact(DisplayName = "Plugin: jwt (schema) errors when 'maximum_expiration' is specified without 'exp' in 'claims_to_verify'")]
    public void Requires_exp_with_maximum_expiration() =>
        Assert.Equal("expected to contain: exp", PluginConfigValidator.Validate(_definition, """{"maximum_expiration":60,"claims_to_verify":["nbf"]}""").ConfigError("claims_to_verify")!.GetValue<string>());

    [Fact]
    public void Requires_a_valid_public_key_for_rsa_secrets()
    {
        var entity = _definition.Entities[0];

        Assert.Equal("jwt_secrets", entity.Name);
        Assert.False(JwtKeys.IsValid("not a key"));
    }
}
