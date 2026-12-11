using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2MultipleAuthFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2MultipleAuthTests(OAuth2MultipleAuthFixture fixture) : IClassFixture<OAuth2MultipleAuthFixture>
{
    [Fact(DisplayName = "multiple auth without anonymous, logical AND passes with all credentials provided")]
    public async Task And_passes_with_all_credentials()
    {
        var headers = await UpstreamHeadersAsync("logical-and.test", ("apikey", "Mouse"), ("Authorization", "bearer " + AndToken));

        Assert.Null(headers["x-anonymous-consumer"]);
        var id = headers["x-consumer-id"]!.GetValue<string>();
        Assert.NotEqual(AnonymousConsumerId, id);
        Assert.True(id is MickeyId or AladdinId);
        Assert.Equal(KeyAuthId, headers["x-credential-identifier"]!.GetValue<string>());
    }

    [Fact(DisplayName = "multiple auth without anonymous, logical AND fails 401, with only the first credential provided")]
    public async Task And_fails_with_only_the_key()
    {
        using var response = await GetAsync("logical-and.test", ("apikey", "Mouse"));

        Assert.Equal(401, (int)response.StatusCode);
        Assert.Equal("Bearer", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "multiple auth without anonymous, logical AND fails 401, with only the second credential provided")]
    public async Task And_fails_with_only_the_token()
    {
        using var response = await GetAsync("logical-and.test", ("Authorization", "bearer " + AndToken));

        Assert.Equal(401, (int)response.StatusCode);
        Assert.Equal("Key", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "multiple auth without anonymous, logical AND fails 401, with no credential provided")]
    public async Task And_fails_without_credentials()
    {
        using var response = await GetAsync("logical-and.test");

        Assert.Equal(401, (int)response.StatusCode);
        Assert.Equal("Bearer", OAuth2Assert.Header(response, "WWW-Authenticate"));
    }

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with all credentials provided")]
    public async Task Or_passes_with_all_credentials()
    {
        var headers = await UpstreamHeadersAsync("logical-or.test", ("apikey", "Mouse"), ("Authorization", "bearer " + OrToken));

        Assert.Null(headers["x-anonymous-consumer"]);
        var id = headers["x-consumer-id"]!.GetValue<string>();
        Assert.True(id is MickeyId or AladdinId);
        Assert.Equal("clientid4567", headers["x-credential-identifier"]!.GetValue<string>());
    }

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with only the first credential provided (higher priority)")]
    public async Task Or_passes_with_only_the_key()
    {
        var headers = await UpstreamHeadersAsync("logical-or.test", ("apikey", "Mouse"), ("X-Authenticated-Scope", "all-access"), ("X-Authenticated-UserId", "admin"));

        Assert.Null(headers["x-anonymous-consumer"]);
        Assert.Equal(MickeyId, headers["x-consumer-id"]!.GetValue<string>());
        Assert.Equal(KeyAuthId, headers["x-credential-identifier"]!.GetValue<string>());
        Assert.Null(headers["x-authenticated-scope"]);
        Assert.Null(headers["x-authenticated-userid"]);
    }

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with only the first credential provided (lower priority)")]
    public async Task Or_passes_with_only_the_jwt()
    {
        var headers = await UpstreamHeadersAsync("logical-or-jwt.test", ("Authorization", "Bearer " + Jwt()), ("X-Authenticated-Scope", "all-access"), ("X-Authenticated-UserId", "admin"));

        Assert.Null(headers["x-anonymous-consumer"]);
        Assert.Equal(MickeyId, headers["x-consumer-id"]!.GetValue<string>());
        Assert.Equal(JwtKey, headers["x-credential-identifier"]!.GetValue<string>());
        Assert.Null(headers["x-authenticated-scope"]);
        Assert.Null(headers["x-authenticated-userid"]);
    }

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with only the second credential provided")]
    public async Task Or_passes_with_only_the_token()
    {
        var headers = await UpstreamHeadersAsync("logical-or.test", ("Authorization", "bearer " + OrToken));

        Assert.Null(headers["x-anonymous-consumer"]);
        Assert.Equal(AladdinId, headers["x-consumer-id"]!.GetValue<string>());
        Assert.Equal("clientid4567", headers["x-credential-identifier"]!.GetValue<string>());
    }

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with no credential provided")]
    public async Task Or_passes_without_credentials()
    {
        var headers = await UpstreamHeadersAsync("logical-or.test");

        Assert.NotNull(headers["x-anonymous-consumer"]);
        Assert.Equal(AnonymousConsumerId, headers["x-consumer-id"]!.GetValue<string>());
        Assert.Null(headers["x-credential-identifier"]);
    }

    private static string Jwt()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var header = Segment("""{"alg":"HS256","typ":"JWT"}""");
        var payload = Segment(new JsonObject { ["iss"] = JwtKey, ["nbf"] = now, ["iat"] = now, ["exp"] = now + 3600 }.ToJsonString());
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(JwtSecret), Encoding.UTF8.GetBytes(header + "." + payload));
        return header + "." + payload + "." + Base64Url(signature);
    }

    private static string Segment(string json) => Base64Url(Encoding.UTF8.GetBytes(json));

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private async Task<JsonNode> UpstreamHeadersAsync(string host, params (string, string)[] headers) =>
        (await OAuth2Assert.UpstreamAsync(await GetAsync(host, headers)))["headers"]!;

    private Task<HttpResponseMessage> GetAsync(string host, params (string, string)[] headers) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.Proxy, HttpMethod.Get, "/request", host, headers: headers);
}
