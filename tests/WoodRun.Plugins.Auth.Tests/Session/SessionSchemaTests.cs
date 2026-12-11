using WoodRun.Plugins.Auth.Session;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Auth.Tests.Session;

public sealed class SessionSchemaTests
{
    private static readonly SessionDefinition _definition = new();

    [Fact]
    public void Fills_the_reference_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal(44, config["secret"]!.GetValue<string>().Length);
        Assert.Equal("cookie", config["storage"]!.GetValue<string>());
        Assert.Equal("default", config["audience"]!.GetValue<string>());
        Assert.Equal(900, config["idling_timeout"]!.GetValue<double>());
        Assert.Equal(3600, config["rolling_timeout"]!.GetValue<double>());
        Assert.Equal(86400, config["absolute_timeout"]!.GetValue<double>());
        Assert.Equal(10, config["stale_ttl"]!.GetValue<double>());
        Assert.Equal("session", config["cookie_name"]!.GetValue<string>());
        Assert.Equal("/", config["cookie_path"]!.GetValue<string>());
        Assert.Equal("Strict", config["cookie_same_site"]!.GetValue<string>());
        Assert.True(config["cookie_http_only"]!.GetValue<bool>());
        Assert.True(config["cookie_secure"]!.GetValue<bool>());
        Assert.False(config["remember"]!.GetValue<bool>());
        Assert.Equal("remember", config["remember_cookie_name"]!.GetValue<string>());
        Assert.Equal(604800, config["remember_rolling_timeout"]!.GetValue<double>());
        Assert.Equal(2592000, config["remember_absolute_timeout"]!.GetValue<double>());
        Assert.Equal("""["POST","DELETE"]""", config["logout_methods"]!.ToJsonString());
        Assert.Equal("session_logout", config["logout_query_arg"]!.GetValue<string>());
        Assert.Equal("session_logout", config["logout_post_arg"]!.GetValue<string>());
        Assert.False(config["read_body_for_logout"]!.GetValue<bool>());
        Assert.False(config["hash_subject"]!.GetValue<bool>());
        Assert.False(config["store_metadata"]!.GetValue<bool>());
        Assert.Null(config["cookie_domain"]);
        Assert.Null(config["response_headers"]);
    }

    [Fact]
    public void Generated_secrets_use_only_letters_and_digits() =>
        Assert.Matches("^[A-Za-z0-9]{44}$", SessionSecrets.Generate());

    [Theory]
    [InlineData("""{"storage":"redis"}""", "storage")]
    [InlineData("""{"cookie_same_site":"strict"}""", "cookie_same_site")]
    [InlineData("""{"logout_methods":["PUT"]}""", "logout_methods")]
    [InlineData("""{"response_headers":["expires"]}""", "response_headers")]
    public void Refuses_values_outside_the_allowed_sets(string config, string field) =>
        Assert.NotNull(PluginConfigValidator.Validate(_definition, config).ConfigError(field));

    [Theory]
    [InlineData("""{"cookie_lifetime":120}""", "rolling_timeout", "120")]
    [InlineData("""{"cookie_idletime":null}""", "idling_timeout", "0")]
    [InlineData("""{"cookie_discard":5}""", "stale_ttl", "5")]
    [InlineData("""{"cookie_samesite":"off"}""", "cookie_same_site", "\"Lax\"")]
    [InlineData("""{"cookie_httponly":false}""", "cookie_http_only", "false")]
    [InlineData("""{"cookie_persistent":true}""", "remember", "true")]
    [InlineData("""{"cookie_renew":600}""", "rolling_timeout", "3600")]
    public void Expands_the_deprecated_shorthands(string config, string field, string expected) =>
        Assert.Equal(expected, PluginConfigValidator.Validate(_definition, config).Entity!["config"]![field]!.ToJsonString());

    [Fact]
    public void Refuses_a_consumer() =>
        Assert.False(PluginConfigValidator.Validate(_definition, "{}", """{"consumer":{"id":"a3ad71a8-6685-4b03-a101-980a953544f6"}}""").IsValid);

    [Fact]
    public void Declares_the_session_entities()
    {
        Assert.Equal(["sessions", "session_metadatas"], _definition.Entities.Select(static entity => entity.Name));
        Assert.Equal("session_id", _definition.Entities[0].EndpointKey);
        Assert.True(_definition.Entities[0].Ttl);
        Assert.False(_definition.Entities[0].DbExport);
        Assert.False(_definition.Entities[1].GenerateAdminApi);
        Assert.Equal(1900, _definition.Priority);
    }
}
