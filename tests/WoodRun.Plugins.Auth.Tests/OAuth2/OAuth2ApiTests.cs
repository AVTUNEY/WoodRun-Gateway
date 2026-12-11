using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.OAuth2;
using WoodRun.Plugins.Testing;
using WoodRun.Schema;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Plugins;
using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2ApiFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2ApiTests(OAuth2ApiFixture fixture) : IClassFixture<OAuth2ApiFixture>
{
    private static readonly OAuth2Definition _definition = new();
    private static readonly SchemaRegistry _registry = EntitySchemas.Build(new EntitySchemaOptions
    {
        Plugins = new PluginSchemaSet([new PluginSchema(_definition.Name, _definition.Schema, _definition.Entities)]),
    });

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ GET retrieves the first page")]
    public async Task Lists_the_credentials_of_a_consumer() =>
        Assert.Equal(3, (await GetJsonAsync("/consumers/get_test/oauth2"))["data"]!.AsArray().Count);

    [Theory(DisplayName = "/consumers/:consumer/oauth2/:id GET retrieves oauth2 credential by id or client id")]
    [InlineData(CredentialId)]
    [InlineData(ClientId)]
    public async Task Gets_a_credential(string key) =>
        Assert.Equal(CredentialId, (await GetJsonAsync("/consumers/bob/oauth2/" + key))["id"]!.GetValue<string>());

    [Theory(DisplayName = "/consumers/:consumer/oauth2/:id GET retrieves credential only if the credential belongs to the specified consumer")]
    [InlineData(CredentialId)]
    [InlineData(ClientId)]
    public async Task Hides_credentials_of_other_consumers(string key)
    {
        using var response = await fixture.Gateway.Admin.GetAsync(new Uri("/consumers/alice/oauth2/" + key, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(404, (int)response.StatusCode);
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST creates oauth2 credential with a hashed client_secret")]
    public async Task Hashes_the_declared_secret()
    {
        var credential = await GetJsonAsync("/consumers/bob/oauth2/" + HashedCredentialId);
        var secret = credential["client_secret"]!.GetValue<string>();

        Assert.True(credential["hash_secret"]!.GetValue<bool>());
        Assert.False(OAuth2Secret.NeedsRehash(secret));
        Assert.True(OAuth2Secret.Verify("test", secret));
        Assert.False(OAuth2Secret.Verify("invalid", secret));
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST creates oauth2 credential without hashing the client_secret")]
    public async Task Keeps_a_plain_secret()
    {
        var credential = await GetJsonAsync("/consumers/bob/oauth2/" + PlainCredentialId);
        var secret = credential["client_secret"]!.GetValue<string>();

        Assert.False(credential["hash_secret"]!.GetValue<bool>());
        Assert.True(OAuth2Secret.NeedsRehash(secret));
        Assert.False(OAuth2Secret.Verify("test", secret));
        Assert.False(OAuth2Secret.Verify("invalid", secret));
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST errors returns bad request")]
    public void Requires_a_name() =>
        Assert.Equal("""{"name":"required field missing"}""", CredentialErrors("{}"));

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST errors returns bad request with invalid redirect_uris")]
    public void Validates_redirect_uris()
    {
        Assert.Equal("""{"redirect_uris":["cannot parse 'not-valid'"]}""", CredentialErrors("""{"name":"Test APP","redirect_uris":["not-valid"]}"""));
        Assert.Equal("""{"redirect_uris":["fragment not allowed in 'http://test.test/#with-fragment'"]}""", CredentialErrors("""{"name":"Test APP","redirect_uris":["http://test.test/#with-fragment"]}"""));
        Assert.Equal("""{"redirect_uris":[null,"cannot parse 'not-valid'"]}""", CredentialErrors("""{"name":"Test APP","redirect_uris":["http://valid.test","not-valid"]}"""));
        Assert.Equal("""{"redirect_uris":[null,"fragment not allowed in 'http://test.test/#with-fragment'"]}""", CredentialErrors("""{"name":"Test APP","redirect_uris":["http://valid.test","http://test.test/#with-fragment"]}"""));
    }

    [Fact(DisplayName = "/oauth2_tokens/ POST errors returns bad request")]
    public void Requires_token_fields()
    {
        var tokens = _registry.Get(OAuth2TokensSchema.Name)!;
        var processed = tokens.ProcessAutoFields([], ProcessContext.Insert).Data!;

        Assert.Equal("""{"credential":"required field missing","expires_in":"required field missing"}""", Sorted(tokens.ValidateInsert(processed).Errors!.ToJson()));
    }

    [Fact(DisplayName = "/oauth2_tokens/ GET retrieves the first page")]
    public async Task Lists_tokens() =>
        Assert.Equal(3, (await GetJsonAsync("/oauth2_tokens"))["data"]!.AsArray().Count);

    [Theory(DisplayName = "/oauth2_tokens/:id GET retrieves oauth2 token by id or access_token")]
    [InlineData(TokenId)]
    [InlineData(AccessToken)]
    public async Task Gets_a_token(string key) =>
        Assert.Equal(TokenId, (await GetJsonAsync("/oauth2_tokens/" + key))["id"]!.GetValue<string>());

    private static string CredentialErrors(string entity)
    {
        var credentials = _registry.Get(OAuth2CredentialsSchema.Name)!;
        var values = JsonNode.Parse(entity)!.AsObject();
        values["consumer"] = new JsonObject { ["id"] = BobId };
        var processed = credentials.ProcessAutoFields(values, ProcessContext.Insert).Data!;
        return Sorted(credentials.ValidateInsert(processed).Errors!.ToJson());
    }

    private static string Sorted(JsonNode node) =>
        RawJson.Of(new JsonObject([.. node.AsObject().OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => KeyValuePair.Create(pair.Key, pair.Value?.DeepClone()))]));

    private async Task<JsonObject> GetJsonAsync(string path)
    {
        using var response = await fixture.Gateway.Admin.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(200, (int)response.StatusCode);
        return await OAuth2Gateway.JsonAsync(response);
    }
}
