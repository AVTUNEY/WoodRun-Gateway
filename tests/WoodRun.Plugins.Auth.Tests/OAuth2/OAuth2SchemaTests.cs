using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.OAuth2;
using WoodRun.Plugins.Testing;
using WoodRun.Schema;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Plugins;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2SchemaTests
{
    private static readonly OAuth2Definition _definition = new();
    private static readonly SchemaRegistry _registry = EntitySchemas.Build(new EntitySchemaOptions
    {
        Plugins = new PluginSchemaSet([new PluginSchema(_definition.Name, _definition.Schema, _definition.Entities)]),
    });

    [Fact(DisplayName = "does not require `scopes` when `mandatory_scope` is false")]
    public void Scopes_are_optional_without_mandatory_scope()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":false}""");

        Assert.True(result.IsValid);
        Assert.Null(result.Errors);
    }

    [Fact(DisplayName = "valid when both `scopes` when `mandatory_scope` are given")]
    public void Scopes_with_mandatory_scope()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":true,"scopes":["email","info"]}""");

        Assert.True(result.IsValid);
        Assert.Null(result.Errors);
    }

    [Fact(DisplayName = "autogenerates `provision_key` when not given")]
    public void Generates_the_provision_key()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":true,"scopes":["email","info"]}""");

        Assert.Null(result.Errors);
        Assert.Equal(32, Config(result)["provision_key"]!.GetValue<string>().Length);
    }

    [Fact(DisplayName = "does not autogenerate `provision_key` when it is given")]
    public void Keeps_a_given_provision_key()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":true,"scopes":["email","info"],"provision_key":"hello"}""");

        Assert.True(result.IsValid);
        Assert.Null(result.Errors);
        Assert.Equal("hello", Config(result)["provision_key"]!.GetValue<string>());
    }

    [Fact(DisplayName = "sets default `auth_header_name` when not given")]
    public void Defaults_the_auth_header_name()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":true,"scopes":["email","info"]}""");

        Assert.Null(result.Errors);
        Assert.Equal(32, Config(result)["provision_key"]!.GetValue<string>().Length);
        Assert.Equal("authorization", Config(result)["auth_header_name"]!.GetValue<string>());
    }

    [Fact(DisplayName = "does not set default value for `auth_header_name` when it is given")]
    public void Keeps_a_given_auth_header_name()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":true,"scopes":["email","info"],"provision_key":"hello","auth_header_name":"custom_header_name"}""");

        Assert.Null(result.Errors);
        Assert.Equal("hello", Config(result)["provision_key"]!.GetValue<string>());
        Assert.Equal("custom_header_name", Config(result)["auth_header_name"]!.GetValue<string>());
    }

    [Fact(DisplayName = "sets refresh_token_ttl to default value if not set")]
    public void Defaults_the_refresh_token_ttl()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":false}""");

        Assert.Null(result.Errors);
        Assert.Equal(1209600, Config(result)["refresh_token_ttl"]!.GetValue<double>());
    }

    [Fact(DisplayName = "sets refresh_token_ttl to too large a value")]
    public void Rejects_a_too_large_refresh_token_ttl()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":false,"refresh_token_ttl":252979200}""");

        Assert.Null(result.Entity);
        Assert.Equal("""{"refresh_token_ttl":"value should be between 0 and 100000000"}""", RawJson.Of(result.ConfigError()));
    }

    [Fact(DisplayName = "defaults to non-persistent refresh tokens")]
    public void Defaults_to_non_persistent_refresh_tokens()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":false}""");

        Assert.Null(result.Errors);
        Assert.False(Config(result)["reuse_refresh_token"]!.GetValue<bool>());
    }

    [Fact(DisplayName = "errors requires at least one flow")]
    public void Requires_a_flow()
    {
        var result = Validate("{}");

        Assert.False(result.IsValid);
        Assert.Equal("at least one of these fields must be true: enable_authorization_code, enable_implicit_grant, enable_client_credentials, enable_password_grant", result.ConfigError()!.GetValue<string>());
    }

    [Fact(DisplayName = "errors requires `scopes` when `mandatory_scope` is true")]
    public void Requires_scopes_with_mandatory_scope()
    {
        var result = Validate("""{"enable_authorization_code":true,"mandatory_scope":true}""");

        Assert.False(result.IsValid);
        Assert.Equal("required field missing", result.ConfigError("scopes")!.GetValue<string>());
    }

    [Fact(DisplayName = "errors when given an invalid service_id on oauth tokens")]
    public void Validates_token_references()
    {
        var tokens = _registry.Get(OAuth2TokensSchema.Name)!;
        var service = Guid.NewGuid().ToString();

        Assert.Equal("""{"credential":{"id":"expected a valid UUID"},"service":{"id":"expected a valid UUID"},"token_type":"required field missing"}""", Errors(tokens, """{"credential":{"id":"foo"},"service":{"id":"bar"},"expires_in":1}"""));
        Assert.Equal("""{"credential":{"id":"expected a valid UUID"},"token_type":"required field missing"}""", Errors(tokens, $$"""{"credential":{"id":"foo"},"service":{"id":"{{service}}"},"expires_in":1}"""));
        Assert.True(tokens.ValidateInsert(JsonNode.Parse($$"""{"credential":{"id":"{{Guid.NewGuid()}}"},"service":{"id":"{{service}}"},"expires_in":1,"token_type":"bearer"}""")!.AsObject()).IsValid);
    }

    [Fact(DisplayName = "errors when given an invalid service_id on oauth authorization codes")]
    public void Validates_code_references()
    {
        var codes = _registry.Get(OAuth2AuthorizationCodesSchema.Name)!;
        var service = Guid.NewGuid().ToString();

        Assert.Equal("""{"credential":{"id":"expected a valid UUID"},"service":{"id":"expected a valid UUID"}}""", Errors(codes, """{"credential":{"id":"foo"},"service":{"id":"bar"}}"""));
        Assert.Equal("""{"credential":{"id":"expected a valid UUID"}}""", Errors(codes, $$$"""{"credential":{"id":"foo"},"service":{"id":"{{{service}}}"}}"""));
        Assert.True(codes.ValidateInsert(JsonNode.Parse($$$"""{"credential":{"id":"{{{Guid.NewGuid()}}}"},"service":{"id":"{{{service}}}"}}""")!.AsObject()).IsValid);
    }

    private static PluginValidation Validate(string config) => PluginConfigValidator.Validate(_definition, config);

    private static JsonObject Config(PluginValidation result) => result.Entity!["config"]!.AsObject();

    private static string Errors(EntitySchema schema, string entity) =>
        RawJson.Of(Sorted(schema.ValidateInsert(JsonNode.Parse(entity)!.AsObject()).Errors!.ToJson()));

    private static JsonNode Sorted(JsonNode node) => node is JsonObject json
        ? new JsonObject([.. json.OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => KeyValuePair.Create(pair.Key, (JsonNode?)Sorted(pair.Value!)))])
        : node.DeepClone();
}
