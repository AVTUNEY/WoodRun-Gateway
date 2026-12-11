using System.Net.Http.Headers;
using static WoodRun.Plugins.Auth.Tests.OAuth2.OAuth2AccessFixture;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

public sealed class OAuth2HideCredentialsTests(OAuth2AccessFixture fixture) : IClassFixture<OAuth2AccessFixture>
{
    [Fact(DisplayName = "does not hide credentials in the body")]
    public async Task Keeps_body_token()
    {
        var echo = await OAuth2Assert.UpstreamAsync(await PostFormAsync("oauth2.test", Token1));

        Assert.Contains("access_token=" + Token1, echo["body"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "hides credentials in the body")]
    public async Task Hides_body_token()
    {
        var echo = await OAuth2Assert.UpstreamAsync(await PostFormAsync("oauth2_3.test", Token3));

        Assert.DoesNotContain("access_token", echo["body"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "does not hide credentials in the querystring")]
    public async Task Keeps_query_token()
    {
        var echo = await OAuth2Assert.UpstreamAsync(await GetAsync("/request?access_token=" + Token1, "oauth2.test"));

        Assert.Equal(Token1, echo["uri_args"]!["access_token"]!.GetValue<string>());
    }

    [Theory(DisplayName = "hides credentials in the querystring")]
    [InlineData("oauth2_3.test", Token3)]
    [InlineData("oauth2_12.test", Token12)]
    public async Task Hides_query_token(string host, string token)
    {
        var echo = await OAuth2Assert.UpstreamAsync(await GetAsync("/request?access_token=" + token, host));

        Assert.Null(echo["uri_args"]!["access_token"]);
    }

    [Fact(DisplayName = "does not hide credentials in the header")]
    public async Task Keeps_header_token()
    {
        var echo = await OAuth2Assert.UpstreamAsync(await GetAsync("/request", "oauth2.test", ("authorization", "bearer " + Token1)));

        Assert.Equal("bearer " + Token1, echo["headers"]!["authorization"]!.GetValue<string>());
    }

    [Fact(DisplayName = "hides credentials in the header")]
    public async Task Hides_header_token()
    {
        var echo = await OAuth2Assert.UpstreamAsync(await GetAsync("/request", "oauth2_3.test", ("authorization", "bearer " + Token3)));

        Assert.Null(echo["headers"]!["authorization"]);
    }

    [Fact(DisplayName = "hides credentials in the custom header")]
    public async Task Hides_custom_header_token()
    {
        var echo = await OAuth2Assert.UpstreamAsync(await GetAsync("/request", "oauth2_12.test", ("custom_header_name", "bearer " + Token12)));

        Assert.Null(echo["headers"]!["authorization"]);
        Assert.Null(echo["headers"]!["custom_header_name"]);
    }

    [Fact(DisplayName = "does not abort when the request body is a multipart form upload")]
    public async Task Multipart_body()
    {
        using var content = new MultipartFormDataContent { { new StringContent("bar"), "foo" } };

        using var response = await OAuth2Gateway.SendAsync(fixture.Gateway.Proxy, HttpMethod.Post, "/request?access_token=" + Token3, "oauth2_3.test", content: content);

        Assert.Equal(200, (int)response.StatusCode);
    }

    private Task<HttpResponseMessage> PostFormAsync(string host, string token)
    {
        var content = new StringContent("access_token=" + token);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");
        return OAuth2Gateway.SendAsync(fixture.Gateway.Proxy, HttpMethod.Post, "/request", host, content: content);
    }

    private Task<HttpResponseMessage> GetAsync(string path, string host, params (string, string)[] headers) =>
        OAuth2Gateway.SendAsync(fixture.Gateway.Proxy, HttpMethod.Get, path, host, headers: headers);
}
