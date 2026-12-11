using System.Net.Http.Headers;
using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2AccessFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2MakingRequestTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    private const string InvalidToken = """{"error":"invalid_token","error_description":"The access token is invalid or has expired"}""";
    private const string InvalidTokenChallenge = "Bearer error=\"invalid_token\", error_description=\"The access token is invalid or has expired\"";

    [Fact(DisplayName = "fails when no access_token is being sent in an application/json body")]
    public async Task No_token_in_json_body()
    {
        var content = new ByteArrayContent([]);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        using var response = await OAuth2Gateway.SendAsync(Ssl, HttpMethod.Post, "/request", "oauth2.test", content: content);

        await OAuth2Assert.JsonAsync(response, 401, OAuth2Assert.Error("invalid_request", "The access token is missing"));
        Assert.Equal("Bearer", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "works when a correct access_token is being sent in the querystring")]
    public async Task Token_in_querystring()
    {
        using var response = await GetAsync("/request?access_token=" + Token1, "oauth2.test");

        Assert.Equal(200, (int)response.StatusCode);
    }

    [Fact(DisplayName = "works when a correct access_token is being sent in the custom header")]
    public async Task Token_in_custom_header()
    {
        using var response = await GetAsync("/request", "oauth2_11.test", ("custom_header_name", "bearer " + Token11));

        Assert.Equal(200, (int)response.StatusCode);
    }

    [Fact(DisplayName = "works when a correct access_token is being sent in duplicate custom headers")]
    public async Task Token_in_duplicate_custom_headers()
    {
        var header = "custom_header_name: bearer " + Token11 + "\r\n";
        var request = "GET /request HTTP/1.1\r\nHost: oauth2_11.test\r\n" + header + header + "Connection: close\r\n\r\n";

        Assert.Equal(200, await OAuth2RawHttp.StatusAsync(fixture.Gateway.Host.ProxyAddresses[1], request));
    }

    [Fact(DisplayName = "fails when missing access_token is being sent in the custom header")]
    public async Task Empty_custom_header()
    {
        using var response = await GetAsync("/request", "oauth2_11.test", ("custom_header_name", ""));

        Assert.Equal(401, (int)response.StatusCode);
        Assert.Equal("Bearer", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "refreshing token fails when scope is mismatching")]
    public async Task Refresh_with_scope_mismatch()
    {
        var body = new System.Text.Json.Nodes.JsonObject { ["refresh_token"] = RefreshScope18, ["client_id"] = "clientid123", ["client_secret"] = "secret123", ["grant_type"] = "refresh_token" };

        using var response = await OAuth2Gateway.SendAsync(Ssl, HttpMethod.Post, "/oauth2/token", "oauth2_19.test", body);

        await OAuth2Assert.JsonAsync(response, 400, OAuth2Assert.Error("invalid_scope", "Scope mismatch"));
    }

    [Fact(DisplayName = "fails when a correct access_token is being sent in the wrong header")]
    public async Task Token_in_wrong_header()
    {
        using var response = await GetAsync("/request", "oauth2_11.test", ("authorization", "bearer " + Token11));

        Assert.Equal(401, (int)response.StatusCode);
        Assert.Equal("Bearer", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Theory(DisplayName = "does not work when requesting a different API")]
    [InlineData("oauth2_3.test")]
    [InlineData("oauth2_4.test")]
    public async Task Token_of_another_api(string host)
    {
        using var response = await GetAsync("/request?access_token=" + Token1, host);

        await OAuth2Assert.JsonAsync(response, 401, InvalidToken);
        Assert.Equal(InvalidTokenChallenge, OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "works when a correct access_token is being sent in a form body")]
    public async Task Token_in_json_body()
    {
        using var response = await OAuth2Gateway.SendAsync(Ssl, HttpMethod.Post, "/request", "oauth2.test", new() { ["access_token"] = Token1 });

        Assert.Equal(200, (int)response.StatusCode);
    }

    [Fact(DisplayName = "does not throw an error when request has no body")]
    public async Task Get_without_body()
    {
        using var response = await GetAsync("/request?access_token=" + Token1, "oauth2.test");

        Assert.Equal(200, (int)response.StatusCode);
    }

    [Theory(DisplayName = "works when a correct access_token is being sent in an authorization header")]
    [InlineData("bearer")]
    [InlineData("token")]
    public async Task Token_in_authorization_header(string scheme)
    {
        using var response = await GetAsync("/request", "oauth2.test", ("Authorization", scheme + " " + Token1));
        var headers = (await OAuth2Assert.UpstreamAsync(response))["headers"]!;

        Assert.Equal(OAuth2Declarative.BobId, headers["x-consumer-id"]!.GetValue<string>());
        Assert.Equal("bob", headers["x-consumer-username"]!.GetValue<string>());
        Assert.Equal("userid123", headers["x-authenticated-userid"]!.GetValue<string>());
        Assert.Equal("email", headers["x-authenticated-scope"]!.GetValue<string>());
        Assert.Equal("clientid123", headers["x-credential-identifier"]!.GetValue<string>());
        Assert.Null(headers["x-anonymous-consumer"]);
    }

    [Fact(DisplayName = "works with right credentials and anonymous")]
    public async Task Right_credentials_and_anonymous()
    {
        using var response = await GetAsync("/request", "oauth2_7.test", ("Authorization", "bearer " + Token7));
        var headers = (await OAuth2Assert.UpstreamAsync(response))["headers"]!;

        Assert.Equal(OAuth2Declarative.BobId, headers["x-consumer-id"]!.GetValue<string>());
        Assert.Equal("bob", headers["x-consumer-username"]!.GetValue<string>());
        Assert.Equal("userid123", headers["x-authenticated-userid"]!.GetValue<string>());
        Assert.Equal("email", headers["x-authenticated-scope"]!.GetValue<string>());
        Assert.Equal("clientid123", headers["x-credential-identifier"]!.GetValue<string>());
        Assert.Null(headers["x-anonymous-consumer"]);
    }

    [Theory(DisplayName = "works with wrong credentials and anonymous")]
    [InlineData("oauth2_7.test")]
    [InlineData("oauth2__c.test")]
    public async Task Wrong_credentials_and_anonymous(string host)
    {
        using var response = await GetAsync("/request", host);
        var headers = (await OAuth2Assert.UpstreamAsync(response))["headers"]!;

        Assert.Equal("true", headers["x-anonymous-consumer"]!.GetValue<string>());
        Assert.Equal("no-body", headers["x-consumer-username"]!.GetValue<string>());
        Assert.Null(headers["x-credential-identifier"]);
    }

    [Fact(DisplayName = "errors when anonymous user doesn't exist")]
    public async Task Missing_anonymous_consumer()
    {
        using var response = await GetAsync("/request", "oauth2_10.test");

        Assert.Equal(500, (int)response.StatusCode);
        Assert.Equal("anonymous consumer " + OAuth2Declarative.MissingAnonymousId + " is configured but doesn't exist", (await OAuth2Gateway.JsonAsync(response))["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "returns success while accessing the correct service after accessing the wrong service first")]
    public async Task Wrong_service_then_right_service()
    {
        using var wrong = await GetAsync("/request?access_token=" + Token1, "oauth2_3.test");
        using var right = await GetAsync("/request?access_token=" + Token1, "oauth2.test");

        Assert.Equal(401, (int)wrong.StatusCode);
        Assert.Equal(200, (int)right.StatusCode);
    }

    private HttpClient Ssl => fixture.Gateway.ProxySsl;

    private Task<HttpResponseMessage> GetAsync(string path, string host, params (string, string)[] headers) =>
        OAuth2Gateway.SendAsync(Ssl, HttpMethod.Get, path, host, headers: headers);
}
