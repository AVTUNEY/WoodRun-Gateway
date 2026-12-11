using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2CodeGrantTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    private const string Authorize = "/oauth2/authorize";

    [Fact(DisplayName = "returns an error when no provision_key is being sent")]
    public async Task No_provision_key()
    {
        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, Authorize, "oauth2.test");

        Assert.Equal(400, (int)response.StatusCode);
        Assert.Equal("""{"error":"invalid_provision_key","error_description":"Invalid provision_key"}""", OAuth2Assert.Sorted(await OAuth2Gateway.JsonAsync(response)));
        Assert.Equal("no-store", response.Headers.CacheControl!.ToString());
        Assert.Equal("no-cache", response.Headers.Pragma.ToString());
    }

    [Fact(DisplayName = "returns an error when no parameter is being sent")]
    public async Task No_parameters() =>
        await AssertBodyAsync(new JsonObject { ["provision_key"] = "provision123" }, """{"error":"invalid_authenticated_userid","error_description":"Missing authenticated_userid parameter"}""");

    [Fact(DisplayName = "returns an error when only provision_key and authenticated_userid are sent")]
    public async Task Only_provision_key_and_user()
    {
        using var response = await PostAsync(Body(clientId: null));

        Assert.Equal(400, (int)response.StatusCode);
        Assert.Equal("""{"error":"invalid_client","error_description":"Invalid client authentication"}""", OAuth2Assert.Sorted(await OAuth2Gateway.JsonAsync(response)));
        Assert.Equal("no-store", response.Headers.CacheControl!.ToString());
        Assert.Equal("no-cache", response.Headers.Pragma.ToString());
    }

    [Fact(DisplayName = "returns an error when only the client_id is being sent")]
    public async Task Only_client_id() =>
        await AssertRedirectAsync(Body(), "http://google.test/callback?error=invalid_scope&error_description=You%20must%20specify%20a%20scope");

    [Fact(DisplayName = "returns an error when an invalid scope is being sent")]
    public async Task Invalid_scope() =>
        await AssertRedirectAsync(Body(scope: "wot"), "http://google.test/callback?error=invalid_scope&error_description=%22wot%22%20is%20an%20invalid%20scope");

    [Fact(DisplayName = "returns an error when no response_type is being sent")]
    public async Task No_response_type() =>
        await AssertRedirectAsync(Body(scope: "email"), "http://google.test/callback?error=unsupported_response_type&error_description=Invalid%20response_type");

    [Fact(DisplayName = "returns an error with a state when no response_type is being sent")]
    public async Task No_response_type_with_state()
    {
        var body = Body(scope: "email");
        body["state"] = "somestate";

        await AssertRedirectAsync(body, "http://google.test/callback?error=unsupported_response_type&error_description=Invalid%20response_type&state=somestate");
    }

    [Fact(DisplayName = "returns error when the redirect_uri does not match")]
    public async Task Redirect_uri_mismatch()
    {
        var body = Body(scope: "email", responseType: "code");
        body["redirect_uri"] = "http://hello.test/";

        await AssertRedirectAsync(body, "http://google.test/callback?error=invalid_request&error_description=Invalid%20redirect_uri%20that%20does%20not%20match%20with%20any%20redirect_uri%20created%20with%20the%20application");
    }

    [Fact(DisplayName = "fails when not under HTTPS")]
    public async Task Fails_without_https()
    {
        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.Proxy, HttpMethod.Post, Authorize, "oauth2.test", Body(scope: "email", responseType: "code"));

        await AssertAccessDeniedAsync(response);
    }

    [Fact(DisplayName = "fails when not under HTTPS and accept_http_if_already_terminated is false")]
    public async Task Fails_with_forwarded_https_when_not_accepted()
    {
        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.Proxy, HttpMethod.Post, Authorize, "oauth2.test", Body(scope: "email", responseType: "code"), [("X-Forwarded-Proto", "https")]);

        await AssertAccessDeniedAsync(response);
    }

    [Fact(DisplayName = "fails with a path when using the DNS")]
    public async Task Fails_with_wrong_provision_key_on_path_host()
    {
        var body = Body(scope: "email", responseType: "code");
        body["provision_key"] = "provision123a";

        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, Authorize, "example-path.test", body);

        Assert.Equal(400, (int)response.StatusCode);
        Assert.Equal("""{"error":"invalid_provision_key","error_description":"Invalid provision_key"}""", OAuth2Assert.Sorted(await OAuth2Gateway.JsonAsync(response)));
    }

    [Fact(DisplayName = "fails when code challenge method is not supported")]
    public async Task Unsupported_challenge_method()
    {
        var body = PublicBody();
        body["code_challenge"] = "1234";
        body["code_challenge_method"] = "foo";

        await AssertRedirectAsync(body, "http://google.test/callback?error=invalid_request&error_description=code_challenge_method%20is%20not%20supported%2c%20must%20be%20S256&state=hello");
    }

    [Fact(DisplayName = "fails when code challenge method is provided without code challenge")]
    public async Task Challenge_method_without_challenge()
    {
        var body = PublicBody();
        body["code_challenge_method"] = "H256";

        await AssertRedirectAsync(body, "http://google.test/callback?error=invalid_request&error_description=code_challenge%20is%20required%20when%20code_method%20is%20present&state=hello");
    }

    [Fact(DisplayName = "fails when code challenge is not included for public client")]
    public async Task Public_client_without_challenge() =>
        await AssertRedirectAsync(PublicBody(), "http://google.test/callback?error=invalid_request&error_description=code_challenge%20is%20required%20for%20public%20clients&state=hello");

    [Fact(DisplayName = "fails when code challenge is not included for confidential client when conf.pkce is strict")]
    public async Task Confidential_client_without_challenge_when_strict()
    {
        var body = PublicBody();
        body["client_id"] = "clientid123";

        await AssertRedirectAsync(body, "http://google.test/callback?error=invalid_request&error_description=code_challenge%20is%20required%20for%20confidential%20clients&state=hello", "oauth2_15.test");
    }

    [Fact(DisplayName = "returns success: answers 500 in DB-less mode because codes cannot be stored")]
    public async Task Success_needs_a_database()
    {
        using var response = await PostAsync(Body(scope: "email", responseType: "code"));

        Assert.Equal(500, (int)response.StatusCode);
        Assert.Equal("An unexpected error occurred", (await OAuth2Gateway.JsonAsync(response))["message"]!.GetValue<string>());
    }

    private static JsonObject Body(string? clientId = "clientid123", string? scope = null, string? responseType = null)
    {
        var body = new JsonObject { ["provision_key"] = "provision123", ["authenticated_userid"] = "id123" };
        Add(body, "client_id", clientId);
        Add(body, "scope", scope);
        Add(body, "response_type", responseType);
        return body;
    }

    private static JsonObject PublicBody() => new()
    {
        ["provision_key"] = "provision123",
        ["client_id"] = "clientid11211",
        ["scope"] = "user.email",
        ["response_type"] = "code",
        ["state"] = "hello",
        ["authenticated_userid"] = "userid123",
    };

    private static void Add(JsonObject body, string name, string? value)
    {
        if (value is not null)
        {
            body[name] = value;
        }
    }

    private Task<HttpResponseMessage> PostAsync(JsonObject body, string host = "oauth2.test") =>
        OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, Authorize, host, body);

    private async Task AssertBodyAsync(JsonObject body, string expected)
    {
        using var response = await PostAsync(body);

        Assert.Equal(400, (int)response.StatusCode);
        Assert.Equal(expected, OAuth2Assert.Sorted(await OAuth2Gateway.JsonAsync(response)));
    }

    private async Task AssertRedirectAsync(JsonObject body, string expected, string host = "oauth2.test")
    {
        using var response = await PostAsync(body, host);

        Assert.Equal(400, (int)response.StatusCode);
        var json = await OAuth2Gateway.JsonAsync(response);
        Assert.Single(json);
        Assert.Equal(expected, json["redirect_uri"]!.GetValue<string>());
    }

    private static async Task AssertAccessDeniedAsync(HttpResponseMessage response)
    {
        Assert.Equal(400, (int)response.StatusCode);
        var json = await OAuth2Gateway.JsonAsync(response);
        Assert.Equal("You must use HTTPS", json["error_description"]!.GetValue<string>());
        Assert.Equal("access_denied", json["error"]!.GetValue<string>());
    }
}
