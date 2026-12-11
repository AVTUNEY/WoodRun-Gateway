using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed partial class OAuth2AuthorizePostgresTests(OAuth2PostgresAccessFixture fixture) : IClassFixture<OAuth2PostgresAccessFixture>
{
    private OAuth2PostgresFlows Flows => fixture.Flows;

    [Fact(DisplayName = "Code Grant works even if redirect_uri contains a query string")]
    public async Task Redirect_uri_with_query() =>
        Assert.Matches(CodeAndFoo(), await RedirectAsync(Body("clientid789"), "oauth2_6.test", ssl: false, forwarded: true));

    [Fact(DisplayName = "Code Grant works with multiple redirect_uris in the application")]
    public async Task Multiple_redirect_uris() =>
        Assert.Matches(OneCode(), await RedirectAsync(Body("clientid456"), "oauth2_6.test", ssl: false, forwarded: true));

    [Fact(DisplayName = "Code Grant works when not under HTTPS but accept_http_if_already_terminated is true")]
    public async Task Terminated_https() =>
        Assert.Matches(Code(), await RedirectAsync(Body(), "oauth2_6.test", ssl: false, forwarded: true));

    [Fact(DisplayName = "Code Grant returns success")]
    public async Task Success() => Assert.Matches(Code(), await RedirectAsync(Body()));

    [Fact(DisplayName = "Code Grant returns success with a path")]
    public async Task With_a_path()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/somepath/oauth2/authorize") { Content = System.Net.Http.Json.JsonContent.Create(Body()) };
        using var response = await fixture.Gateway.ProxySsl.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Matches(Code(), (await OAuth2PostgresFlows.JsonAsync(response, 200))["redirect_uri"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Code Grant returns success when requesting the url with final slash")]
    public async Task Final_slash() => Assert.Matches(Code(), await RedirectAsync(Body(), path: "/oauth2/authorize/"));

    [Fact(DisplayName = "Code Grant returns success with a state")]
    public async Task With_state()
    {
        var body = Body();
        body["state"] = "hello";
        using var response = await Flows.PostAsync("/oauth2/authorize", "oauth2.test", body);

        Assert.Matches(CodeAndState(), (await OAuth2PostgresFlows.JsonAsync(response, 200))["redirect_uri"]!.GetValue<string>());
        Assert.Equal("no-store", response.Headers.CacheControl!.ToString());
        Assert.Equal("no-cache", response.Headers.Pragma.ToString());
    }

    [Theory(DisplayName = "Code Grant returns success and store authenticated user properties")]
    [InlineData("email")]
    [InlineData("user.email")]
    public async Task Stores_user_properties(string scope)
    {
        var body = Body();
        body["scope"] = scope;
        body["state"] = "hello";
        body["authenticated_userid"] = "userid123";
        var code = OAuth2PostgresAssert.Match(CodeAndState(), await RedirectAsync(body));
        var stored = (await OAuth2PostgresAssert.SelectAsync(fixture.Gateway, "oauth2_authorization_codes", "code", code))!;

        Assert.Equal(code, stored["code"]!.GetValue<string>());
        Assert.Equal("userid123", stored["authenticated_userid"]!.GetValue<string>());
        Assert.Equal(scope, stored["scope"]!.GetValue<string>());
        Assert.Equal(fixture.Client1Id, stored["credential"]!["id"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Code Grant returns success when code challenge is not included for public client when conf.pkce is none")]
    public async Task Public_client_without_challenge_when_none() =>
        Assert.Matches(CodeAndState(), await RedirectAsync(Public(), "oauth2_14.test"));

    [Theory(DisplayName = "Code Grant returns success and saves code challenge (defaulting the method to S256)")]
    [InlineData(null)]
    [InlineData("S256")]
    public async Task Saves_the_challenge(string? method)
    {
        var body = Public();
        body["code_challenge"] = "1234";
        if (method is not null)
        {
            body["code_challenge_method"] = method;
        }

        var code = OAuth2PostgresAssert.Match(CodeAndState(), await RedirectAsync(body));
        var stored = (await OAuth2PostgresAssert.SelectAsync(fixture.Gateway, "oauth2_authorization_codes", "code", code))!;

        Assert.Equal("1234", stored["challenge"]!.GetValue<string>());
        Assert.Equal("S256", stored["challenge_method"]!.GetValue<string>());
    }

    private static JsonObject Body(string clientId = "clientid123") => new()
    {
        ["provision_key"] = "provision123",
        ["authenticated_userid"] = "id123",
        ["client_id"] = clientId,
        ["scope"] = "email",
        ["response_type"] = "code",
    };

    private static JsonObject Public() => new()
    {
        ["provision_key"] = "provision123",
        ["client_id"] = "clientid11211",
        ["scope"] = "user.email",
        ["response_type"] = "code",
        ["state"] = "hello",
        ["authenticated_userid"] = "userid123",
    };

    private async Task<string> RedirectAsync(JsonObject body, string host = "oauth2.test", bool ssl = true, bool forwarded = false, string path = "/oauth2/authorize")
    {
        using var response = await Flows.PostAsync(path, host, body, forwarded ? [("X-Forwarded-Proto", "https")] : null, ssl);
        return (await OAuth2PostgresFlows.JsonAsync(response, 200))["redirect_uri"]!.GetValue<string>();
    }

    [GeneratedRegex(@"^http://google\.test/callback\?code=\w{32}$", RegexOptions.CultureInvariant)]
    private static partial Regex Code();

    [GeneratedRegex(@"^http://google\.test/callback\?code=(\w{32})&state=hello$", RegexOptions.CultureInvariant)]
    private static partial Regex CodeAndState();

    [GeneratedRegex(@"^http://google\.test/callback\?code=\w{32}&foo=bar$", RegexOptions.CultureInvariant)]
    private static partial Regex CodeAndFoo();

    [GeneratedRegex(@"^http://one\.test/one/\?code=\w{32}$", RegexOptions.CultureInvariant)]
    private static partial Regex OneCode();
}
