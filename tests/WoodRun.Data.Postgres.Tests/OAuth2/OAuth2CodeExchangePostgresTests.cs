using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2CodeExchangePostgresTests(OAuth2PostgresAccessFixture fixture) : IClassFixture<OAuth2PostgresAccessFixture>
{
    private OAuth2PostgresFlows Flows => fixture.Flows;

    [Theory(DisplayName = "OAuth2 Access Token returns success without and with state")]
    [InlineData(null)]
    [InlineData("wot")]
    public async Task Exchanges_a_code(string? state)
    {
        var body = Exchange(await Flows.ProvisionCodeAsync());
        if (state is not null)
        {
            body["state"] = state;
        }

        await OAuth2PostgresAssert.TokenAsync(await PostAsync(body));
    }

    [Fact(DisplayName = "OAuth2 Access Token sets the right upstream headers")]
    public async Task Sets_upstream_headers()
    {
        var token = await OAuth2PostgresAssert.TokenAsync(await PostAsync(Exchange(await Flows.ProvisionCodeAsync())));
        using var response = await Flows.GetAsync("/request?access_token=" + token["access_token"], "oauth2.test");
        var headers = (await OAuth2PostgresFlows.JsonAsync(response, 200))["headers"]!;

        Assert.NotNull(headers["x-consumer-id"]);
        Assert.Equal("bob", headers["x-consumer-username"]!.GetValue<string>());
        Assert.Equal("email", headers["x-authenticated-scope"]!.GetValue<string>());
        Assert.Equal("userid123", headers["x-authenticated-userid"]!.GetValue<string>());
        Assert.Equal("clientid123", headers["x-credential-identifier"]!.GetValue<string>());
    }

    [Fact(DisplayName = "OAuth2 Access Token fails when an authorization code is used more than once")]
    public async Task Code_used_twice()
    {
        var code = await Flows.ProvisionCodeAsync();

        await OAuth2PostgresAssert.TokenAsync(await PostAsync(Exchange(code)));
        var second = await OAuth2PostgresFlows.JsonAsync(await PostAsync(Exchange(code)), 400);

        Assert.Equal("""{"error":"invalid_request","error_description":"Invalid code"}""", Sorted(second));
    }

    [Theory(DisplayName = "OAuth2 Access Token succeeds when using code challenge (body client_id or authorization header)")]
    [InlineData(null)]
    [InlineData("Basic Y2xpZW50aWQxMTIxMQ==")]
    [InlineData("Basic Y2xpZW50aWQxMTIxMTo=")]
    [InlineData("Basic Y2xpZW50aWQxMTIxMTogICAg")]
    public async Task Exchanges_a_pkce_code(string? authorization)
    {
        var (challenge, verifier) = OAuth2PostgresFlows.PkceTokens();
        var code = await Flows.ProvisionCodeAsync(clientId: "clientid11211", challenge: challenge);
        var body = new JsonObject { ["code"] = code, ["grant_type"] = "authorization_code", ["code_verifier"] = verifier };
        if (authorization is null)
        {
            body["client_id"] = "clientid11211";
        }

        await OAuth2PostgresAssert.TokenAsync(await Flows.PostAsync("/oauth2/token", "oauth2.test", body, authorization is null ? null : [("Authorization", authorization)]));
    }

    [Theory(DisplayName = "OAuth2 Access Token succeeds when code challenge contains padding or + or / characters")]
    [InlineData("abcdelfhigklmnopqrstuvwxyz0123456789abcdefg", "2aC4cMSkAsMRtZbhHhiZkDW3sddRf_iTRGil1r9gi8w=")]
    [InlineData("abcdelfhigklmnopqrstuvwxyz0123456789abcdefghijklmnop9", "0LoS6Gtrw16r07+ZXsCf8MeAi21QHmKc3LJdUCA5w/o=")]
    public async Task Normalizes_the_challenge(string verifier, string challenge)
    {
        var code = await Flows.ProvisionCodeAsync(clientId: "clientid11211", challenge: challenge);

        await OAuth2PostgresAssert.TokenAsync(await PostAsync(new() { ["code"] = code, ["client_id"] = "clientid11211", ["grant_type"] = "authorization_code", ["code_verifier"] = verifier }));
    }

    [Theory(DisplayName = "OAuth2 Access Token succeeds when no code verifier provided for confidential app without pkce")]
    [InlineData("oauth2_14.test")]
    [InlineData("oauth2_16.test")]
    public async Task Confidential_app_without_pkce(string host) =>
        await OAuth2PostgresAssert.TokenAsync(await PostAsync(Exchange(await Flows.ProvisionCodeAsync(host)), host));

    [Fact(DisplayName = "OAuth2 Access Token fails when exchanging a code created by a different plugin instance when both plugin instances set global_credentials to true")]
    public async Task Code_of_another_plugin()
    {
        var code = await Flows.ProvisionCodeAsync("oauth2_16.test");

        Assert.Equal("""{"error":"invalid_request","error_description":"Invalid code"}""", Sorted(await OAuth2PostgresFlows.JsonAsync(await PostAsync(Exchange(code), "oauth2_17.test"), 400)));
    }

    [Fact(DisplayName = "OAuth2 Access Token should not fail when plugin_id is not present which indicates it's an old code")]
    public async Task Old_code_without_plugin()
    {
        var code = await Flows.ProvisionCodeAsync("oauth2_16.test");
        var stored = (await OAuth2PostgresAssert.SelectAsync(fixture.Gateway, "oauth2_authorization_codes", "code", code))!;
        var dao = fixture.Gateway.Host.Node.Database!.Daos["oauth2_authorization_codes"];
        var updated = await dao.UpdateAsync(new JsonObject { ["id"] = stored["id"]!.GetValue<string>() }, new JsonObject { ["plugin"] = null }, DaoOptions.Default, TestContext.Current.CancellationToken);
        Assert.Null(updated.Error);

        using var response = await PostAsync(Exchange(code), "oauth2_16.test");

        Assert.Equal(200, (int)response.StatusCode);
    }

    private static JsonObject Exchange(string code) =>
        new() { ["code"] = code, ["client_id"] = "clientid123", ["client_secret"] = "secret123", ["grant_type"] = "authorization_code" };

    private static string Sorted(JsonObject json) =>
        new JsonObject([.. json.OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => KeyValuePair.Create(pair.Key, pair.Value?.DeepClone()))]).ToJsonString();

    private Task<HttpResponseMessage> PostAsync(JsonObject body, string host = "oauth2.test") =>
        Flows.PostAsync("/oauth2/token", host, body);
}
