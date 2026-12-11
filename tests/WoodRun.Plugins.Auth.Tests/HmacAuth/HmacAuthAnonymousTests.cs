using System.Net;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthAnonymousTests(HmacAccessFixture fixture) : IClassFixture<HmacAccessFixture>
{
    private static readonly string _date = HmacSigner.Date;

    [Fact(DisplayName = "should pass with valid credentials and anonymous")]
    public async Task Passes_with_valid_credentials_and_anonymous()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date);
        var authorization = $"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date\",signature=\"{signature}\"";

        var response = await HmacRequests.GetAsync(fixture.Gateway.Proxy, "hmacauth2.test", "/request", ("date", _date), ("authorization", authorization));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(authorization, response.UpstreamHeader("authorization"));
        Assert.Equal("bob", response.UpstreamHeader("x-consumer-username"));
        Assert.Equal("bob", response.UpstreamHeader("x-credential-identifier"));
        Assert.Null(response.UpstreamHeader("x-anonymous-consumer"));
    }

    [Fact(DisplayName = "should pass with invalid credentials and anonymous")]
    public async Task Passes_with_invalid_credentials_and_anonymous()
    {
        var response = await HmacRequests.GetAsync(fixture.Gateway.Proxy, "hmacauth2.test", "/request");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("true", response.UpstreamHeader("x-anonymous-consumer"));
        Assert.Equal("no-body", response.UpstreamHeader("x-consumer-username"));
        Assert.Null(response.UpstreamHeader("x-credential-identifier"));
    }

    [Fact(DisplayName = "should pass with invalid credentials and username in anonymous")]
    public async Task Passes_with_anonymous_username()
    {
        var response = await HmacRequests.GetAsync(fixture.Gateway.Proxy, "hmacauth7.test", "/request");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("true", response.UpstreamHeader("x-anonymous-consumer"));
        Assert.Equal("no-body", response.UpstreamHeader("x-consumer-username"));
    }

    [Fact(DisplayName = "errors when anonymous user doesn't exist")]
    public async Task Errors_when_anonymous_consumer_is_missing()
    {
        var response = await HmacRequests.GetAsync(fixture.Gateway.Proxy, "hmacauth3.test", "/request");

        Assert.Equal(HttpStatusCode.InternalServerError, response.Status);
        Assert.Equal($"anonymous consumer {HmacAccessConfig.MissingAnonymousId} is configured but doesn't exist", response.Message);
    }
}
