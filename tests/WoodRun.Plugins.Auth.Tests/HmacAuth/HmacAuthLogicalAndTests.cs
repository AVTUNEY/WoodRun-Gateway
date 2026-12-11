using System.Net;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthLogicalAndTests(HmacMultipleAuthFixture fixture) : IClassFixture<HmacMultipleAuthFixture>
{
    private const string Host = "logical-and.test";

    [Fact(DisplayName = "multiple auth without anonymous, logical AND passes with all credentials provided")]
    public async Task Passes_with_all_credentials()
    {
        var response = await GetAsync(("apikey", "Mouse"), ("Authorization", HmacMultipleAuthFixture.Authorization), ("date", HmacSigner.Date));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.UpstreamHeader("x-anonymous-consumer"));
        var id = response.UpstreamHeader("x-consumer-id");
        Assert.NotNull(id);
        Assert.NotEqual(HmacMultipleAuthFixture.AnonymousId, id);
        Assert.Contains(id, new[] { HmacMultipleAuthFixture.MickeyId, HmacMultipleAuthFixture.AladdinId });
    }

    [Fact(DisplayName = "multiple auth without anonymous, logical AND fails 401, with only the first credential provided")]
    public async Task Fails_with_only_the_first_credential()
    {
        var response = await GetAsync(("apikey", "Mouse"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("hmac", response.WwwAuthenticate);
    }

    [Fact(DisplayName = "multiple auth without anonymous, logical AND fails 401, with only the second credential provided")]
    public async Task Fails_with_only_the_second_credential()
    {
        var response = await GetAsync(("Authorization", HmacMultipleAuthFixture.Authorization), ("date", HmacSigner.Date));

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("Key", response.WwwAuthenticate);
    }

    [Fact(DisplayName = "multiple auth without anonymous, logical AND fails 401, with no credential provided")]
    public async Task Fails_without_credentials()
    {
        var response = await GetAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Equal("Key", response.WwwAuthenticate);
    }

    private Task<HmacResponse> GetAsync(params (string Name, string Value)[] headers) =>
        HmacRequests.GetAsync(fixture.Gateway.Proxy, Host, "/request", headers);
}
