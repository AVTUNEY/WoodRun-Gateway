using System.Text.Json.Nodes;
using WoodRun.Plugins.Auth.OAuth2;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2CredentialsApiPostgresTests(OAuth2ApiPostgresFixture fixture) : IClassFixture<OAuth2ApiPostgresFixture>
{
    private OAuth2AdminClient Admin => new(fixture.Gateway.Admin);

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST creates a oauth2 credential")]
    public async Task Creates_a_credential()
    {
        var body = await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray("http://google.test/") });
        Assert.Equal(fixture.BobId, body["consumer"]!["id"]!.GetValue<string>());
        Assert.Equal("Test APP", body["name"]!.GetValue<string>());
        Assert.Equal("""["http://google.test/"]""", body["redirect_uris"]!.ToJsonString());

        body = await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "Test APP" });
        Assert.Equal(fixture.BobId, body["consumer"]!["id"]!.GetValue<string>());
        Assert.True(body.ContainsKey("redirect_uris") && body["redirect_uris"] is null);
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST creates an oauth2 credential with tags")]
    public async Task Creates_with_tags()
    {
        var body = await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "Tags APP", ["redirect_uris"] = new JsonArray("http://example.test/"), ["tags"] = new JsonArray("tag1", "tag2") });

        Assert.Equal("""["tag1","tag2"]""", body["tags"]!.ToJsonString());
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST creates a oauth2 credential with multiple redirect_uris")]
    public async Task Creates_with_multiple_redirect_uris()
    {
        var body = await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray("http://google.test/", "http://google.example/") });

        Assert.Equal("""["http://google.test/","http://google.example/"]""", body["redirect_uris"]!.ToJsonString());
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST creates multiple oauth2 credentials with the same client_secret")]
    public async Task Creates_with_the_same_secret()
    {
        await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray("http://google.test/"), ["client_secret"] = "secret123" });
        await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/sally/oauth2", new() { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray("http://google.test/"), ["client_secret"] = "secret123" });
    }

    [Theory(DisplayName = "/consumers/:consumer/oauth2/ POST creates oauth2 credential with or without hashing the client_secret")]
    [InlineData(true, null)]
    [InlineData(true, "test")]
    [InlineData(false, null)]
    [InlineData(false, "test")]
    public async Task Hashes_the_secret_when_asked(bool hash, string? secret)
    {
        var request = new JsonObject { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray("http://google.test/") };
        if (hash)
        {
            request["hash_secret"] = true;
        }

        if (secret is not null)
        {
            request["client_secret"] = secret;
        }

        var body = await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", request);
        var stored = body["client_secret"]!.GetValue<string>();
        Assert.Equal(hash, body["hash_secret"]!.GetValue<bool>());
        Assert.Equal(!hash, OAuth2Secret.NeedsRehash(stored));
        if (secret is not null)
        {
            Assert.Equal(hash, OAuth2Secret.Verify("test", stored));
            Assert.False(OAuth2Secret.Verify("invalid", stored));
        }
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST errors returns bad request")]
    public async Task Requires_a_name() =>
        Assert.Equal("""{"name":"required field missing"}""", OAuth2AdminClient.Fields(await Admin.ExpectAsync(400, HttpMethod.Post, "/consumers/bob/oauth2", [])));

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ POST errors returns bad request with invalid redirect_uris")]
    public async Task Validates_redirect_uris()
    {
        Assert.Equal("""{"redirect_uris":["cannot parse 'not-valid'"]}""", await RedirectErrorsAsync("not-valid"));
        Assert.Equal("""{"redirect_uris":["fragment not allowed in 'http://test.test/#with-fragment'"]}""", await RedirectErrorsAsync("http://test.test/#with-fragment"));
        Assert.Equal("""{"redirect_uris":[null,"cannot parse 'not-valid'"]}""", await RedirectErrorsAsync("http://valid.test", "not-valid"));
        Assert.Equal("""{"redirect_uris":[null,"fragment not allowed in 'http://test.test/#with-fragment'"]}""", await RedirectErrorsAsync("http://valid.test", "http://test.test/#with-fragment"));
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ PUT creates an oauth2 credential")]
    public async Task Put_creates_a_credential()
    {
        var body = await Admin.ExpectAsync(200, HttpMethod.Put, "/consumers/bob/oauth2/client_one", new() { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray("http://google.test/") });
        Assert.Equal("client_one", body["client_id"]!.GetValue<string>());
        Assert.Equal("""["http://google.test/"]""", body["redirect_uris"]!.ToJsonString());

        body = await Admin.ExpectAsync(200, HttpMethod.Put, "/consumers/bob/oauth2/client_one", new() { ["name"] = "Test APP" });
        Assert.Equal(fixture.BobId, body["consumer"]!["id"]!.GetValue<string>());
        Assert.Null(body["redirect_uris"]);
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ PUT errors returns bad request")]
    public async Task Put_requires_a_name() =>
        Assert.Equal("""{"name":"required field missing"}""", OAuth2AdminClient.Fields(await Admin.ExpectAsync(400, HttpMethod.Put, "/consumers/bob/oauth2/client_two", [])));

    [Fact(DisplayName = "/consumers/:consumer/oauth2/ GET retrieves the first page")]
    public async Task Lists_the_first_page()
    {
        await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers", new() { ["username"] = "get_test" });
        for (var index = 1; index <= 3; index++)
        {
            await Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/get_test/oauth2", new() { ["name"] = "app" + index, ["redirect_uris"] = new JsonArray("https://example.test/") });
        }

        Assert.Equal(3, (await Admin.ExpectAsync(200, HttpMethod.Get, "/consumers/get_test/oauth2"))["data"]!.AsArray().Count);
    }

    private async Task<string> RedirectErrorsAsync(params string[] uris) =>
        OAuth2AdminClient.Fields(await Admin.ExpectAsync(400, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "Test APP", ["redirect_uris"] = new JsonArray([.. uris.Select(static uri => (JsonNode)uri)]) }));
}
