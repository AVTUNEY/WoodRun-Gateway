using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2ClientCredentialsTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    private const string TokenPath = "/oauth2/token";
    private const string Host = "oauth2_4.test";
    private const string WrongBasic = "Basic Y2xpZW50aWQxMjM6c2VjcmV0MTI0";

    [Fact(DisplayName = "returns an error when client_secret is not sent")]
    public async Task Missing_secret() =>
        await OAuth2Assert.JsonAsync(await PostAsync(new() { ["client_id"] = "clientid123", ["scope"] = "email", ["response_type"] = "token" }), 400, OAuth2Assert.Error("invalid_client", "Invalid client authentication"));

    [Fact(DisplayName = "returns an error when empty client_id and empty client_secret is sent")]
    public async Task Empty_client_id_and_secret() =>
        await OAuth2Assert.JsonAsync(await PostAsync(new() { ["client_id"] = "", ["client_secret"] = "", ["scope"] = "email", ["response_type"] = "token", ["grant_type"] = "client_credentials" }), 400, OAuth2Assert.Error("invalid_client", "Invalid client authentication"));

    [Fact(DisplayName = "returns an error when missing client_id and missing client_secret is sent")]
    public async Task Missing_client_id_and_secret() =>
        await OAuth2Assert.JsonAsync(await PostAsync(new() { ["scope"] = "email", ["response_type"] = "token", ["grant_type"] = "client_credentials" }), 400, OAuth2Assert.Error("invalid_client", "Invalid client authentication"));

    [Fact(DisplayName = "returns an error when empty client_id and empty client_secret is sent regardless of method - without realm")]
    public async Task Get_is_rejected_without_realm()
    {
        using var response = await GetTokenAsync(Host);

        await OAuth2Assert.JsonAsync(response, 405, OAuth2Assert.Error("invalid_method", "The HTTP method GET is invalid for the token endpoint"));
        Assert.Equal("Bearer error=\"invalid_method\", error_description=\"The HTTP method GET is invalid for the token endpoint\"", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "returns an error when empty client_id and empty client_secret is sent regardless of method - with realm")]
    public async Task Get_is_rejected_with_realm()
    {
        using var response = await GetTokenAsync("oauth2_5.test");

        await OAuth2Assert.JsonAsync(response, 405, OAuth2Assert.Error("invalid_method", "The HTTP method GET is invalid for the token endpoint"));
        Assert.Equal("Bearer realm=\"test-oauth2\", error=\"invalid_method\", error_description=\"The HTTP method GET is invalid for the token endpoint\"", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "returns an error when grant_type is not sent")]
    public async Task Missing_grant_type() =>
        await OAuth2Assert.JsonAsync(await PostAsync(new() { ["client_id"] = "clientid123", ["client_secret"] = "secret123", ["scope"] = "email", ["response_type"] = "token" }), 400, OAuth2Assert.Error("unsupported_grant_type", "Invalid grant_type"));

    [Fact(DisplayName = "fails when not under HTTPS")]
    public async Task Fails_without_https()
    {
        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.Proxy, HttpMethod.Post, TokenPath, Host, Credentials());
        var json = await OAuth2Gateway.JsonAsync(response);

        Assert.Equal(400, (int)response.StatusCode);
        Assert.Equal("You must use HTTPS", json["error_description"]!.GetValue<string>());
        Assert.Equal("access_denied", json["error"]!.GetValue<string>());
    }

    [Fact(DisplayName = "fails when setting authenticated_userid and no provision_key")]
    public async Task User_without_provision_key()
    {
        var body = Credentials();
        body["authenticated_userid"] = "user123";

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_provision_key", "Invalid provision_key"));
    }

    [Fact(DisplayName = "fails when setting authenticated_userid and invalid provision_key")]
    public async Task User_with_invalid_provision_key()
    {
        var body = Credentials();
        body["authenticated_userid"] = "user123";
        body["provision_key"] = "hello";

        await OAuth2Assert.JsonAsync(await PostAsync(body), 400, OAuth2Assert.Error("invalid_provision_key", "Invalid provision_key"));
    }

    [Fact(DisplayName = "returns an error with a wrong authorization header")]
    public async Task Wrong_authorization_header()
    {
        using var response = await PostAsync(new() { ["scope"] = "email", ["grant_type"] = "client_credentials" }, [("Authorization", WrongBasic)]);

        await OAuth2Assert.JsonAsync(response, 401, OAuth2Assert.Error("invalid_client", "Invalid client authentication"));
        Assert.Equal("Basic realm=\"OAuth2.0\"", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "returns success: answers 500 in DB-less mode because tokens cannot be stored")]
    public async Task Success_needs_a_database()
    {
        using var response = await PostAsync(Credentials());

        Assert.Equal(500, (int)response.StatusCode);
    }

    private static JsonObject Credentials() => new()
    {
        ["client_id"] = "clientid123",
        ["client_secret"] = "secret123",
        ["scope"] = "email",
        ["grant_type"] = "client_credentials",
    };

    private Task<HttpResponseMessage> PostAsync(JsonObject body, IEnumerable<(string, string)>? headers = null) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, TokenPath, Host, body, headers);

    private Task<HttpResponseMessage> GetTokenAsync(string host) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Get, TokenPath + "?client_id&grant_type=client_credentials&client_secret", host, []);
}
