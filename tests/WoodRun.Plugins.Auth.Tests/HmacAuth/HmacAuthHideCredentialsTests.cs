using System.Net;
using WoodRun.Plugins.Auth.Tests.Support;

namespace WoodRun.Plugins.Auth.Tests.HmacAuth;

public sealed class HmacAuthHideCredentialsTests(HmacAccessFixture fixture) : IClassFixture<HmacAccessFixture>
{
    private const string Host = "hmacauth8.test";

    private static readonly string _date = HmacSigner.Date;
    private static readonly string _authorization = Authorization();

    [Fact]
    public async Task Removes_the_authorization_header_from_the_upstream_request()
    {
        var response = await HmacRequests.GetAsync(fixture.Gateway.Proxy, Host, "/request", ("date", _date), ("authorization", _authorization));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.UpstreamHeader("authorization"));
        Assert.Equal("bob", response.UpstreamHeader("x-credential-identifier"));
    }

    [Fact]
    public async Task Keeps_the_authorization_header_when_proxy_authorization_carries_the_signature()
    {
        var response = await HmacRequests.GetAsync(fixture.Gateway.Proxy, Host, "/request",
            ("date", _date), ("proxy-authorization", _authorization), ("authorization", "hello"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.UpstreamHeader("proxy-authorization"));
        Assert.Equal("hello", response.UpstreamHeader("authorization"));
    }

    private static string Authorization()
    {
        var signature = HmacSigner.Sha1(HmacAccessConfig.Secret, "date: " + _date);
        return $"hmac username=\"bob\",algorithm=\"hmac-sha1\",headers=\"date\",signature=\"{signature}\"";
    }
}
