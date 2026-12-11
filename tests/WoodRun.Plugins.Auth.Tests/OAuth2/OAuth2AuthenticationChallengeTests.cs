using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2AccessFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2AuthenticationChallengeTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    private const string InvalidToken = """{"error":"invalid_token","error_description":"The access token is invalid or has expired"}""";
    private const string InvalidTokenChallenge = "Bearer error=\"invalid_token\", error_description=\"The access token is invalid or has expired\"";

    [Fact(DisplayName = "returns 401 Unauthorized without error if it lacks any authentication information")]
    public async Task No_authentication_information()
    {
        using var response = await GetAsync("/request");

        await OAuth2Assert.JsonAsync(response, 401, OAuth2Assert.Error("invalid_request", "The access token is missing"));
        Assert.Equal("Bearer", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "returns 401 Unauthorized when an invalid access token is being sent via url parameter")]
    public async Task Invalid_token_in_url()
    {
        using var response = await GetAsync("/request?access_token=invalid");

        await OAuth2Assert.JsonAsync(response, 401, InvalidToken);
        Assert.Equal(InvalidTokenChallenge, OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "returns 401 Unauthorized when an invalid access token is being sent via the Authorization header")]
    public async Task Invalid_token_in_header()
    {
        using var response = await GetAsync("/request", ("Authorization", "bearer invalid"));

        await OAuth2Assert.JsonAsync(response, 401, InvalidToken);
        Assert.Equal(InvalidTokenChallenge, OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "returns 401 Unauthorized when token has expired")]
    public async Task Expired_token()
    {
        using var response = await GetAsync("/request", ("Authorization", "bearer " + ExpiredToken));

        await OAuth2Assert.JsonAsync(response, 401, InvalidToken);
        Assert.Equal(InvalidTokenChallenge, OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    private Task<HttpResponseMessage> GetAsync(string path, params (string, string)[] headers) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.ProxySsl, HttpMethod.Get, path, "oauth2.test", headers: headers);
}
