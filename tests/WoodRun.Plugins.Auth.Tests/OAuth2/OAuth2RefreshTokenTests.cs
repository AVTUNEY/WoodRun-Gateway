using System.Text.Json.Nodes;
using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2AccessFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2RefreshTokenTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    private const string InvalidClient = """{"error":"invalid_client","error_description":"Invalid client authentication"}""";

    [Fact(DisplayName = "does not refresh an invalid access token")]
    public async Task Invalid_refresh_token() =>
        await OAuth2Assert.JsonAsync(await PostAsync(Refresh("hello", "clientid123", "secret123")), 400, OAuth2Assert.Error("invalid_request", "Invalid refresh_token"));

    [Fact(DisplayName = "fails to refresh when a secret provided for public app")]
    public async Task Secret_for_public_app() =>
        await OAuth2Assert.JsonAsync(await PostAsync(Refresh(RefreshPublic, "clientid11211", "secret11211")), 400, OAuth2Assert.Error("invalid_request", "client_secret is disallowed for public clients"));

    [Fact(DisplayName = "fails to refresh when no secret provided for confidential app")]
    public async Task No_secret_for_confidential_app() =>
        await OAuth2Assert.JsonAsync(await PostAsync(Refresh(RefreshToken1, "clientid123", null)), 400, InvalidClient);

    [Fact(DisplayName = "refreshes an valid access token and checks that it belongs to the application")]
    public async Task Refresh_token_of_another_application()
    {
        using var response = await PostAsync(Refresh(Refresh333, "clientid123", "secret123"));

        await OAuth2Assert.JsonAsync(response, 400, InvalidClient);
        OAuth2Assert.NoStore(response);
    }

    [Fact(DisplayName = "refreshes an valid access token: answers 500 in DB-less mode because tokens cannot be stored")]
    public async Task Refresh_needs_a_database()
    {
        using var response = await PostAsync(Refresh(RefreshToken1, "clientid123", "secret123"));

        Assert.Equal(500, (int)response.StatusCode);
    }

    private static JsonObject Refresh(string refreshToken, string clientId, string? secret)
    {
        var body = new JsonObject { ["refresh_token"] = refreshToken, ["client_id"] = clientId, ["grant_type"] = "refresh_token" };
        if (secret is not null)
        {
            body["client_secret"] = secret;
        }

        return body;
    }

    private Task<HttpResponseMessage> PostAsync(JsonObject body) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Post, "/oauth2/token", "oauth2.test", body);
}
