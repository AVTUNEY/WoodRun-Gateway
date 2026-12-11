using System.Net;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthLogicalOrTests(HmacMultipleAuthFixture fixture) : IClassFixture<HmacMultipleAuthFixture>
{
    private const string Host = "logical-or.test";

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with all credentials provided")]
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

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with only the first credential provided")]
    public async Task Passes_with_only_the_first_credential()
    {
        var response = await GetAsync(("apikey", "Mouse"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.UpstreamHeader("x-anonymous-consumer"));
        Assert.Equal(HmacMultipleAuthFixture.MickeyId, response.UpstreamHeader("x-consumer-id"));
    }

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with only the second credential provided")]
    public async Task Passes_with_only_the_second_credential()
    {
        var response = await GetAsync(("Authorization", HmacMultipleAuthFixture.Authorization), ("date", HmacSigner.Date));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.UpstreamHeader("x-anonymous-consumer"));
        Assert.Equal(HmacMultipleAuthFixture.AladdinId, response.UpstreamHeader("x-consumer-id"));
    }

    [Fact(DisplayName = "multiple auth with anonymous, logical OR passes with no credential provided")]
    public async Task Passes_without_credentials()
    {
        var response = await GetAsync();

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.UpstreamHeader("x-anonymous-consumer"));
        Assert.Equal(HmacMultipleAuthFixture.AnonymousId, response.UpstreamHeader("x-consumer-id"));
    }

    private Task<HmacResponse> GetAsync(params (string Name, string Value)[] headers) =>
        HmacRequests.GetAsync(fixture.Gateway.Proxy, Host, "/request", headers);
}
