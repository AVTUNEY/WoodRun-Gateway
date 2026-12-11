using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2TokensApiPostgresTests(OAuth2ApiPostgresFixture fixture, PostgresServer server) : IClassFixture<OAuth2ApiPostgresFixture>
{
    private const string MissingFields = """{"credential":"required field missing","expires_in":"required field missing"}""";

    private OAuth2AdminClient Admin => new(fixture.Gateway.Admin);

    [Fact(DisplayName = "/oauth2_tokens/ POST creates a oauth2 token")]
    public async Task Creates_a_token()
    {
        var credential = await CredentialAsync();
        var body = await Admin.ExpectAsync(201, HttpMethod.Post, "/oauth2_tokens", Token(credential));

        Assert.Equal(credential, body["credential"]!["id"]!.GetValue<string>());
        Assert.Equal(10, body["expires_in"]!.GetValue<int>());
        Assert.False(string.IsNullOrEmpty(body["access_token"]!.GetValue<string>()));
        Assert.NotNull(body["service"]!["id"]);
        Assert.Null(body["refresh_token"]);
        Assert.Equal("bearer", body["token_type"]!.GetValue<string>());
    }

    [Fact(DisplayName = "/oauth2_tokens/ POST errors returns bad request")]
    public async Task Post_requires_fields() =>
        Assert.Equal(MissingFields, Sorted(await Admin.ExpectAsync(400, HttpMethod.Post, "/oauth2_tokens", [])));

    [Fact(DisplayName = "/oauth2_tokens/ GET retrieves the first page")]
    public async Task Lists_tokens()
    {
        await using var gateway = await OAuth2PostgresGateway.StartAsync(server);
        var admin = new OAuth2AdminClient(gateway.Admin);
        var service = Id(await admin.ExpectAsync(201, HttpMethod.Post, "/services", new() { ["host"] = "oauth2_token.test" }));
        await admin.ExpectAsync(201, HttpMethod.Post, "/consumers", new() { ["username"] = "bob" });
        var credential = Id(await admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray("https://example.test/") }));
        for (var index = 0; index < 3; index++)
        {
            await admin.ExpectAsync(201, HttpMethod.Post, "/oauth2_tokens", new() { ["credential"] = new JsonObject { ["id"] = credential }, ["service"] = new JsonObject { ["id"] = service }, ["expires_in"] = 10 });
        }

        Assert.Equal(3, (await admin.ExpectAsync(200, HttpMethod.Get, "/oauth2_tokens"))["data"]!.AsArray().Count);
    }

    [Fact(DisplayName = "/oauth2_tokens/:id GET retrieves oauth2 token by id and by access_token")]
    public async Task Gets_a_token()
    {
        var token = await Admin.ExpectAsync(201, HttpMethod.Post, "/oauth2_tokens", Token(await CredentialAsync()));

        Assert.Equal(Id(token), Id(await Admin.ExpectAsync(200, HttpMethod.Get, "/oauth2_tokens/" + Id(token))));
        Assert.Equal(Id(token), Id(await Admin.ExpectAsync(200, HttpMethod.Get, "/oauth2_tokens/" + token["access_token"])));
    }

    [Fact(DisplayName = "/oauth2_tokens/:id PUT creates an oauth2 credential")]
    public async Task Put_creates_a_token()
    {
        var credential = await CredentialAsync();
        var body = await Admin.ExpectAsync(200, HttpMethod.Put, "/oauth2_tokens/foobar", Token(credential));

        Assert.Equal(credential, body["credential"]!["id"]!.GetValue<string>());
        Assert.Equal(10, body["expires_in"]!.GetValue<int>());
        Assert.Equal("foobar", body["access_token"]!.GetValue<string>());
        Assert.Null(body["refresh_token"]);
        Assert.Equal("bearer", body["token_type"]!.GetValue<string>());
    }

    [Fact(DisplayName = "/oauth2_tokens/:id PUT errors returns bad request")]
    public async Task Put_requires_fields() =>
        Assert.Equal(MissingFields, Sorted(await Admin.ExpectAsync(400, HttpMethod.Put, "/oauth2_tokens/foobar", [])));

    [Fact(DisplayName = "/oauth2_tokens/:id PATCH updates a token by id and by access_token")]
    public async Task Patches_a_token()
    {
        var token = await Admin.ExpectAsync(201, HttpMethod.Post, "/oauth2_tokens", Token(await CredentialAsync()));

        Assert.Equal(20, (await Admin.ExpectAsync(200, HttpMethod.Patch, "/oauth2_tokens/" + Id(token), new() { ["expires_in"] = 20 }))["expires_in"]!.GetValue<int>());
        Assert.Equal(400, (await Admin.ExpectAsync(200, HttpMethod.Patch, "/oauth2_tokens/" + token["access_token"], new() { ["expires_in"] = 400 }))["expires_in"]!.GetValue<int>());
    }

    [Fact(DisplayName = "/oauth2_tokens/:id PATCH errors handles invalid input")]
    public async Task Patch_validates_input()
    {
        var token = await Admin.ExpectAsync(201, HttpMethod.Post, "/oauth2_tokens", Token(await CredentialAsync()));

        Assert.Equal("""{"expires_in":"expected an integer"}""", OAuth2AdminClient.Fields(await Admin.ExpectAsync(400, HttpMethod.Patch, "/oauth2_tokens/" + Id(token), new() { ["expires_in"] = "hello" })));
    }

    [Fact(DisplayName = "/oauth2_tokens/:id DELETE deletes a token")]
    public async Task Deletes_a_token() =>
        await Admin.ExpectAsync(204, HttpMethod.Delete, "/oauth2_tokens/" + Id(await Admin.ExpectAsync(201, HttpMethod.Post, "/oauth2_tokens", Token(await CredentialAsync()))));

    [Theory(DisplayName = "/oauth2_tokens/:id DELETE errors returns 204 on inexisting tokens")]
    [InlineData("blah")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Delete_of_unknown_token(string key) =>
        await Admin.ExpectAsync(204, HttpMethod.Delete, "/oauth2_tokens/" + key);

    private async Task<string> CredentialAsync() =>
        Id(await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray("https://example.test/") }));

    private JsonObject Token(string credential) => new()
    {
        ["credential"] = new JsonObject { ["id"] = credential },
        ["service"] = new JsonObject { ["id"] = fixture.ServiceId },
        ["expires_in"] = 10,
    };

    private static string Sorted(JsonObject body) =>
        new JsonObject([.. body["fields"]!.AsObject().OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => KeyValuePair.Create(pair.Key, pair.Value?.DeepClone()))]).ToJsonString();

    private static string Id(JsonObject entity) => entity["id"]!.GetValue<string>();
}
