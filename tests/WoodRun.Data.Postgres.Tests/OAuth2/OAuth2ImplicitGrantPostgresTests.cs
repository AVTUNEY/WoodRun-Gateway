using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed partial class OAuth2ImplicitGrantPostgresTests(OAuth2PostgresAccessFixture fixture) : IClassFixture<OAuth2PostgresAccessFixture>
{
    [Fact(DisplayName = "Implicit Grant returns success")]
    public async Task Success()
    {
        using var response = await fixture.Flows.PostAsync("/oauth2/authorize", "oauth2.test", Body("email"));

        Assert.Matches(Token(), (await OAuth2PostgresFlows.JsonAsync(response, 200))["redirect_uri"]!.GetValue<string>());
        Assert.Equal("no-store", response.Headers.CacheControl!.ToString());
        Assert.Equal("no-cache", response.Headers.Pragma.ToString());
    }

    [Fact(DisplayName = "Implicit Grant returns success and the state")]
    public async Task Success_with_state()
    {
        var body = Body("email");
        body["state"] = "wot";

        Assert.Matches(TokenAndState(), await RedirectAsync(body));
    }

    [Fact(DisplayName = "Implicit Grant returns success and the token should have the right expiration")]
    public async Task Stores_the_expiration()
    {
        var token = await StoredAsync(Body("email"));

        Assert.Equal(5, token["expires_in"]!.GetValue<double>());
        Assert.Null(token["refresh_token"]);
    }

    [Fact(DisplayName = "Implicit Grant returns success and store authenticated user properties")]
    public async Task Stores_user_properties()
    {
        var token = await StoredAsync(Body("email  profile", "userid123"));

        Assert.Equal("userid123", token["authenticated_userid"]!.GetValue<string>());
        Assert.Equal("email profile", token["scope"]!.GetValue<string>());
        Assert.Equal(5, token["expires_in"]!.GetValue<double>());
        Assert.Null(token["refresh_token"]);
    }

    [Fact(DisplayName = "Implicit Grant returns set the right upstream headers")]
    public async Task Sets_upstream_headers()
    {
        var accessToken = OAuth2PostgresAssert.Match(Token(), await RedirectAsync(Body("email  profile", "userid123")));
        using var response = await fixture.Flows.GetAsync("/request?access_token=" + accessToken, "oauth2.test");
        var headers = (await OAuth2PostgresFlows.JsonAsync(response, 200))["headers"]!;

        Assert.NotNull(headers["x-consumer-id"]);
        Assert.Equal("bob", headers["x-consumer-username"]!.GetValue<string>());
        Assert.Equal("email profile", headers["x-authenticated-scope"]!.GetValue<string>());
        Assert.Equal("userid123", headers["x-authenticated-userid"]!.GetValue<string>());
        Assert.Equal("clientid123", headers["x-credential-identifier"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Making a request returns success and the token should have the right expiration when a custom header is passed")]
    public async Task Custom_header_plugin_expiration()
    {
        var body = Body("email");
        body["client_id"] = "clientid1011";
        var accessToken = OAuth2PostgresAssert.Match(Token(), await RedirectAsync(body, "oauth2_11.test"));
        var token = (await OAuth2PostgresAssert.SelectAsync(fixture.Gateway, "oauth2_tokens", "access_token", accessToken))!;

        Assert.Equal(7, token["expires_in"]!.GetValue<double>());
        Assert.Null(token["refresh_token"]);
    }

    private static JsonObject Body(string scope, string userId = "id123") => new()
    {
        ["provision_key"] = "provision123",
        ["authenticated_userid"] = userId,
        ["client_id"] = "clientid123",
        ["scope"] = scope,
        ["response_type"] = "token",
    };

    private async Task<JsonObject> StoredAsync(JsonObject body)
    {
        var accessToken = OAuth2PostgresAssert.Match(Token(), await RedirectAsync(body));
        var token = (await OAuth2PostgresAssert.SelectAsync(fixture.Gateway, "oauth2_tokens", "access_token", accessToken))!;
        Assert.Equal(accessToken, token["access_token"]!.GetValue<string>());
        return token;
    }

    private async Task<string> RedirectAsync(JsonObject body, string host = "oauth2.test")
    {
        using var response = await fixture.Flows.PostAsync("/oauth2/authorize", host, body);
        return (await OAuth2PostgresFlows.JsonAsync(response, 200))["redirect_uri"]!.GetValue<string>();
    }

    [GeneratedRegex(@"^http://google\.test/callback#access_token=(\w{32})&expires_in=\d+&token_type=bearer$", RegexOptions.CultureInvariant)]
    private static partial Regex Token();

    [GeneratedRegex(@"^http://google\.test/callback#access_token=\w{32}&expires_in=\d+&state=wot&token_type=bearer$", RegexOptions.CultureInvariant)]
    private static partial Regex TokenAndState();
}
