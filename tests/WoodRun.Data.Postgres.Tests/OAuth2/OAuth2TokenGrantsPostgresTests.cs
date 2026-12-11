using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

public sealed class OAuth2TokenGrantsPostgresTests(OAuth2PostgresAccessFixture fixture) : IClassFixture<OAuth2PostgresAccessFixture>
{
    private const string Basic123 = "Basic Y2xpZW50aWQxMjM6c2VjcmV0MTIz";

    [Theory(DisplayName = "Client Credentials returns success")]
    [InlineData("clientid123", "secret123", null)]
    [InlineData("clientid456", "secret456", null)]
    [InlineData("clientid456", "secret456", "http://two.test/two")]
    [InlineData("clientid10112", "secret10112", null)]
    public async Task Client_credentials(string clientId, string secret, string? redirectUri)
    {
        var body = Credentials(clientId, secret);
        if (redirectUri is not null)
        {
            body["redirect_uri"] = redirectUri;
        }

        await OAuth2PostgresAssert.TokenAsync(await PostAsync("oauth2_4.test", body), refresh: false);
    }

    [Fact(DisplayName = "Client Credentials returns success with authenticated_userid and valid provision_key")]
    public async Task Client_credentials_with_user() =>
        await OAuth2PostgresAssert.TokenAsync(await PostAsync("oauth2_4.test", WithUser(Credentials("clientid123", "secret123"), "hello")), refresh: false);

    [Fact(DisplayName = "Client Credentials returns success with authorization header")]
    public async Task Client_credentials_with_header() =>
        await OAuth2PostgresAssert.TokenAsync(await PostAsync("oauth2_4.test", new() { ["scope"] = "email", ["grant_type"] = "client_credentials" }, Basic123), refresh: false);

    [Fact(DisplayName = "Client Credentials returns success with authorization header and client_id body param")]
    public async Task Client_credentials_with_header_and_client_id() =>
        await OAuth2PostgresAssert.TokenAsync(await PostAsync("oauth2_4.test", new() { ["client_id"] = "clientid123", ["scope"] = "email", ["grant_type"] = "client_credentials" }, Basic123), refresh: false);

    [Fact(DisplayName = "Client Credentials sets the right upstream headers")]
    public async Task Client_credentials_upstream_headers()
    {
        var token = await OAuth2PostgresAssert.TokenAsync(await PostAsync("oauth2_4.test", WithUser(Credentials("clientid123", "secret123"), "hello")), refresh: false);

        await AssertHeadersAsync("oauth2_4.test", token, "hello");
    }

    [Fact(DisplayName = "Password Grant returns success")]
    public async Task Password_grant() =>
        await OAuth2PostgresAssert.TokenAsync(await PostAsync("oauth2_5.test", Password(includeClient: true)));

    [Fact(DisplayName = "Password Grant returns success with authorization header")]
    public async Task Password_with_header() =>
        await OAuth2PostgresAssert.TokenAsync(await PostAsync("oauth2_5.test", Password(includeClient: false), Basic123));

    [Fact(DisplayName = "Password Grant sets the right upstream headers")]
    public async Task Password_upstream_headers()
    {
        var token = await OAuth2PostgresAssert.TokenAsync(await PostAsync("oauth2_5.test", Password(includeClient: false), Basic123));

        await AssertHeadersAsync("oauth2_5.test", token, "id123");
    }

    private async Task AssertHeadersAsync(string host, JsonObject token, string userId)
    {
        using var response = await fixture.Flows.GetAsync("/request?access_token=" + token["access_token"], host);
        var headers = (await OAuth2PostgresFlows.JsonAsync(response, 200))["headers"]!;

        Assert.NotNull(headers["x-consumer-id"]);
        Assert.Equal("bob", headers["x-consumer-username"]!.GetValue<string>());
        Assert.Equal("email", headers["x-authenticated-scope"]!.GetValue<string>());
        Assert.Equal(userId, headers["x-authenticated-userid"]!.GetValue<string>());
        Assert.Equal("clientid123", headers["x-credential-identifier"]!.GetValue<string>());
    }

    private static JsonObject Credentials(string clientId, string secret) =>
        new() { ["client_id"] = clientId, ["client_secret"] = secret, ["scope"] = "email", ["grant_type"] = "client_credentials" };

    private static JsonObject WithUser(JsonObject body, string userId)
    {
        body["authenticated_userid"] = userId;
        body["provision_key"] = "provision123";
        return body;
    }

    private static JsonObject Password(bool includeClient)
    {
        var body = new JsonObject { ["provision_key"] = "provision123", ["authenticated_userid"] = "id123", ["scope"] = "email", ["grant_type"] = "password" };
        if (includeClient)
        {
            body["client_id"] = "clientid123";
            body["client_secret"] = "secret123";
        }

        return body;
    }

    private Task<HttpResponseMessage> PostAsync(string host, JsonObject body, string? authorization = null) =>
        fixture.Flows.PostAsync("/oauth2/token", host, body, authorization is null ? null : [("Authorization", authorization)]);
}
