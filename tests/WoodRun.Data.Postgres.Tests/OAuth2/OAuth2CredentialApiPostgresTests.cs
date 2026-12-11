using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2CredentialApiPostgresTests(OAuth2ApiPostgresFixture fixture) : IClassFixture<OAuth2ApiPostgresFixture>
{
    private const string BothRequired = """{"@entity":["all or none of these fields must be set: 'hash_secret', 'client_secret'"]}""";

    private OAuth2AdminClient Admin => new(fixture.Gateway.Admin);

    [Fact(DisplayName = "/consumers/:consumer/oauth2/:id GET retrieves oauth2 credential by id and by client id")]
    public async Task Gets_by_id_and_client_id()
    {
        var credential = await CreateAsync();

        Assert.Equal(Id(credential), Id(await Admin.ExpectAsync(200, HttpMethod.Get, "/consumers/bob/oauth2/" + Id(credential))));
        Assert.Equal(Id(credential), Id(await Admin.ExpectAsync(200, HttpMethod.Get, "/consumers/bob/oauth2/" + credential["client_id"])));
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/:id GET retrieves credential only if the credential belongs to the specified consumer")]
    public async Task Hides_credentials_of_other_consumers()
    {
        var credential = await CreateAsync();

        await Admin.ExpectAsync(200, HttpMethod.Get, "/consumers/bob/oauth2/" + Id(credential));
        await Admin.ExpectAsync(404, HttpMethod.Get, "/consumers/alice/oauth2/" + Id(credential));
        await Admin.ExpectAsync(404, HttpMethod.Get, "/consumers/alice/oauth2/" + credential["client_id"]);
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/:id PATCH updates a credential by id and by client id")]
    public async Task Patches_by_id_and_client_id()
    {
        var credential = await CreateAsync();

        Assert.Equal("4321", (await Admin.ExpectAsync(200, HttpMethod.Patch, "/consumers/bob/oauth2/" + Id(credential), new() { ["name"] = "4321" }))["name"]!.GetValue<string>());
        Assert.Equal("4321UDP", (await Admin.ExpectAsync(200, HttpMethod.Patch, "/consumers/bob/oauth2/" + credential["client_id"], new() { ["name"] = "4321UDP" }))["name"]!.GetValue<string>());
    }

    [Fact(DisplayName = "/consumers/:consumer/oauth2/:id PATCH errors handles invalid input")]
    public async Task Patch_validates_redirect_uris() =>
        Assert.Equal("""{"redirect_uris":["cannot parse 'not-valid'"]}""", OAuth2AdminClient.Fields(await Admin.ExpectAsync(400, HttpMethod.Patch, "/consumers/bob/oauth2/" + Id(await CreateAsync()), new() { ["redirect_uris"] = new JsonArray("not-valid") })));

    [Fact(DisplayName = "/consumers/:consumer/oauth2/:id PATCH errors updating client_secret requires hash_secret")]
    public async Task Secret_needs_hash_flag() =>
        Assert.Equal(BothRequired, OAuth2AdminClient.Fields(await Admin.ExpectAsync(400, HttpMethod.Patch, "/consumers/bob/oauth2/" + Id(await CreateAsync()), new() { ["client_secret"] = "test" })));

    [Fact(DisplayName = "/consumers/:consumer/oauth2/:id PATCH errors updating hash_secret requires client_secret")]
    public async Task Hash_flag_needs_secret() =>
        Assert.Equal(BothRequired, OAuth2AdminClient.Fields(await Admin.ExpectAsync(400, HttpMethod.Patch, "/consumers/bob/oauth2/" + Id(await CreateAsync()), new() { ["hash_secret"] = true })));

    [Fact(DisplayName = "/consumers/:consumer/oauth2/:id DELETE deletes a credential")]
    public async Task Deletes_a_credential() =>
        await Admin.ExpectAsync(204, HttpMethod.Delete, "/consumers/bob/oauth2/" + Id(await CreateAsync()));

    [Theory(DisplayName = "/consumers/:consumer/oauth2/:id DELETE errors returns 404")]
    [InlineData("blah")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Delete_of_unknown_credential(string key) =>
        await Admin.ExpectAsync(404, HttpMethod.Delete, "/consumers/bob/oauth2/" + key);

    [Fact(DisplayName = "/oauth2 POST does not create oauth2 credential when missing consumer")]
    public async Task Post_requires_a_consumer() =>
        Assert.Equal("schema violation (consumer: required field missing)", (await Admin.ExpectAsync(400, HttpMethod.Post, "/oauth2", new() { ["name"] = "test", ["redirect_uris"] = new JsonArray("http://localhost/") }))["message"]!.GetValue<string>());

    [Fact(DisplayName = "/oauth2 POST creates oauth2 credential")]
    public async Task Post_creates_a_credential() =>
        Assert.Equal("test", (await Admin.ExpectAsync(201, HttpMethod.Post, "/oauth2", new() { ["name"] = "test", ["redirect_uris"] = new JsonArray("http://localhost/"), ["consumer"] = new JsonObject { ["id"] = fixture.BobId } }))["name"]!.GetValue<string>());

    [Fact(DisplayName = "/oauth2/:client_id_or_id PUT does not create oauth2 credential when missing consumer")]
    public async Task Put_requires_a_consumer() =>
        Assert.Equal("schema violation (consumer: required field missing)", (await Admin.ExpectAsync(400, HttpMethod.Put, "/oauth2/client-1", new() { ["name"] = "test", ["redirect_uris"] = new JsonArray("http://localhost/") }))["message"]!.GetValue<string>());

    [Fact(DisplayName = "/oauth2/:client_id_or_id PUT creates oauth2 credential")]
    public async Task Put_creates_a_credential()
    {
        var body = await Admin.ExpectAsync(200, HttpMethod.Put, "/oauth2/client-1", new() { ["name"] = "test", ["redirect_uris"] = new JsonArray("http://localhost/"), ["consumer"] = new JsonObject { ["id"] = fixture.BobId } });

        Assert.Equal("client-1", body["client_id"]!.GetValue<string>());
        Assert.Equal("test", body["name"]!.GetValue<string>());
    }

    private Task<JsonObject> CreateAsync() =>
        Admin.ExpectAsync(201, HttpMethod.Post, "/consumers/bob/oauth2", new() { ["name"] = "test app", ["redirect_uris"] = new JsonArray("https://example.test/") });

    private static string Id(JsonObject entity) => entity["id"]!.GetValue<string>();
}
