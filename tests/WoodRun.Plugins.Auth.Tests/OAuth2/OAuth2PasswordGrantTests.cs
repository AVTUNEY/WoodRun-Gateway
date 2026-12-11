using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2PasswordGrantTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    private const string TokenPath = "/oauth2/token";
    private const string Host = "oauth2_5.test";

    [Fact(DisplayName = "blocks unauthorized requests - with no realm set")]
    public async Task Blocks_without_realm()
    {
        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Get, "/request", "oauth2_4.test");

        await OAuth2Assert.JsonAsync(response, 401, OAuth2Assert.Error("invalid_request", "The access token is missing"));
        Assert.Equal("Bearer", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "blocks unauthorized requests - with realm set")]
    public async Task Blocks_with_realm()
    {
        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Get, "/request", Host);

        await OAuth2Assert.JsonAsync(response, 401, OAuth2Assert.Error("invalid_request", "The access token is missing"));
        Assert.Equal("Bearer realm=\"test-oauth2\"", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "returns an error when client_secret is not sent")]
    public async Task Missing_secret() =>
        await OAuth2Assert.JsonAsync(await PostAsync(new() { ["client_id"] = "clientid123", ["scope"] = "email", ["response_type"] = "token" }), 400, OAuth2Assert.Error("invalid_client", "Invalid client authentication"));

    [Fact(DisplayName = "returns an error when grant_type is not sent")]
    public async Task Missing_grant_type() =>
        await OAuth2Assert.JsonAsync(await PostAsync(new() { ["client_id"] = "clientid123", ["client_secret"] = "secret123", ["scope"] = "email", ["response_type"] = "token" }), 400, OAuth2Assert.Error("unsupported_grant_type", "Invalid grant_type"));

    [Fact(DisplayName = "fails when no provision key is being sent")]
    public async Task Missing_provision_key_with_response_type()
    {
        var body = Password();
        body.Remove("provision_key");
        body.Remove("authenticated_userid");
        body["response_type"] = "token";

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_provision_key", "Invalid provision_key"));
    }

    [Fact(DisplayName = "fails when no provision key is being sent (without response_type)")]
    public async Task Missing_provision_key()
    {
        var body = Password();
        body.Remove("provision_key");
        body.Remove("authenticated_userid");

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_provision_key", "Invalid provision_key"));
    }

    [Fact(DisplayName = "fails when no authenticated user id is being sent")]
    public async Task Missing_authenticated_userid()
    {
        var body = Password();
        body.Remove("authenticated_userid");

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_authenticated_userid", "Missing authenticated_userid parameter"));
    }

    [Fact(DisplayName = "returns an error with a wrong authorization header")]
    public async Task Wrong_authorization_header()
    {
        var body = new JsonObject { ["provision_key"] = "provision123", ["authenticated_userid"] = "id123", ["scope"] = "email", ["grant_type"] = "password" };

        using var response = await PostAsync(body, [("Authorization", "Basic Y2xpZW50aWQxMjM6c2VjcmV0MTI0")]);

        await OAuth2Assert.JsonAsync(response, 401, OAuth2Assert.Error("invalid_client", "Invalid client authentication"));
        Assert.Equal("Basic realm=\"OAuth2.0\"", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "fails when secret does not match for non-authorization_code grant type")]
    public async Task Wrong_secret()
    {
        var body = Password();
        body["client_secret"] = "bogus";

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_client", "Invalid client authentication"));
    }

    [Fact(DisplayName = "returns HTTP 400 when scope is not a string")]
    public async Task Scope_must_be_a_string()
    {
        JsonNode[] invalid = [new JsonArray("email"), 123, false];
        foreach (var value in invalid)
        {
            var body = Password();
            body["scope"] = value;

            await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_scope", "scope must be a string"));
        }
    }

    private static JsonObject Password() => new()
    {
        ["provision_key"] = "provision123",
        ["authenticated_userid"] = "id123",
        ["client_id"] = "clientid123",
        ["client_secret"] = "secret123",
        ["scope"] = "email",
        ["grant_type"] = "password",
    };

    private Task<HttpResponseMessage> PostAsync(JsonObject body, IEnumerable<(string, string)>? headers = null) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, TokenPath, Host, body, headers);
}
