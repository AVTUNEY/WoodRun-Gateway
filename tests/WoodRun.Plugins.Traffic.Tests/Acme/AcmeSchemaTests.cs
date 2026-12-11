using System.Text.Json.Nodes;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

public sealed class AcmeSchemaTests
{
    private static readonly AcmeDefinition _definition = new(PluginServices.Default);

    [Theory(DisplayName = "Plugin: acme (schema) accepts valid configs")]
    [InlineData("accepts valid config", """{"account_email":"example@example.com","api_uri":"https://api.acme.org"}""")]
    [InlineData("must accept ToS for Let's Encrypt (accepted)", """{"account_email":"example@example.com","api_uri":"https://acme-v02.api.letsencrypt.org","tos_accepted":true}""")]
    [InlineData("accepts valid account_key with key_set", """{"account_email":"example@example.com","api_uri":"https://api.acme.org","account_key":{"key_id":"123","key_set":"my-key-set"}}""")]
    [InlineData("accepts valid account_key without key_set", """{"account_email":"example@example.com","api_uri":"https://api.acme.org","account_key":{"key_id":"123"}}""")]
    [InlineData("accepts valid redis config", """{"account_email":"example@example.com","storage":"redis","storage_config":{"redis":{"host":"localhost"}}}""")]
    public void Accepts_valid_configs(string name, string config)
    {
        var result = PluginConfigValidator.Validate(_definition, config);

        Assert.True(result.IsValid, name + ": " + RawJson.Of(result.Errors?.ToJson()));
    }

    [Theory(DisplayName = "Plugin: acme (schema) rejects invalid configs")]
    [InlineData("rejects invalid email", """{"account_email":"notaemail","api_uri":"https://api.acme.org"}""",
        """{"config":{"account_email":"invalid value: notaemail"}}""")]
    [InlineData("must accept ToS for Let's Encrypt (unaccepted,staging)", """{"account_email":"example@example.com","api_uri":"https://acme-staging-v02.api.letsencrypt.org"}""",
        """{"@entity":["terms of service must be accepted, see https://letsencrypt.org/repository/"],"config":{"tos_accepted":"value must be true"}}""")]
    [InlineData("must accept ToS for Let's Encrypt (unaccepted)", """{"account_email":"example@example.com","api_uri":"https://acme-v02.api.letsencrypt.org"}""",
        """{"@entity":["terms of service must be accepted, see https://letsencrypt.org/repository/"],"config":{"tos_accepted":"value must be true"}}""")]
    [InlineData("rejects invalid redis config", """{"account_email":"example@example.com","storage":"redis","storage_config":{"redis":{}}}""",
        """{"@entity":["failed conditional validation given value of field 'config.storage'"],"config":{"storage_config":{"redis":{"host":"required field missing"}}}}""")]
    public void Rejects_invalid_configs(string name, string config, string expected)
    {
        var result = PluginConfigValidator.Validate(_definition, config);

        Assert.False(result.IsValid, name);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), result.Errors!.ToJson()), name + ": " + RawJson.Of(result.Errors!.ToJson()));
    }

    [Fact(DisplayName = "Plugin: acme (schema) fills storage defaults")]
    public void Fills_storage_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"account_email":"example@example.com"}""").Entity!["config"]!;

        Assert.Equal("shm", config["storage"]!.GetValue<string>());
        Assert.Equal("woodrun", config["storage_config"]!["shm"]!["shm_name"]!.GetValue<string>());
        Assert.Equal("https://acme-v02.api.letsencrypt.org/directory", config["api_uri"]!.GetValue<string>());
        Assert.Equal(4096, config["rsa_key_size"]!.GetValue<double>());
        Assert.True(config["enable_ipv4_common_name"]!.GetValue<bool>());
    }
}
