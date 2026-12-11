using System.Net;
using WoodRun.Plugins.Auth.Tests.Session.Support;
using static WoodRun.Plugins.Auth.Tests.Session.Support.SessionDeclarations;

namespace WoodRun.Plugins.Auth.Tests.Session;

public sealed class SessionAccessRequestTests(SessionAccessGateway fixture) : IClassFixture<SessionAccessGateway>
{
    private SessionGateway Gateway => fixture.Gateway;

    [Fact(DisplayName = "plugin attaches Set-Cookie and cookie response headers")]
    public async Task Attaches_set_cookie()
    {
        using var response = await Gateway.SendAsync(HttpMethod.Get, "/test1/status/200", "gateway.test", ("apikey", ApiKey));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(SessionGateway.SetCookies(response));
        Assert.Equal("session", cookie.Split('=', 2)[0]);
        var parts = cookie.Split("; ");
        Assert.Equal("SameSite=Strict", parts[2]);
        Assert.Equal("Secure", parts[3]);
        Assert.Equal("HttpOnly", parts[4]);
    }

    [Fact(DisplayName = "cookie works as authentication after initial auth plugin")]
    public async Task Cookie_authenticates_after_the_auth_plugin()
    {
        using var anonymous = await Gateway.SendAsync(HttpMethod.Get, "/test2/status/200", "gateway.test");
        Assert.Equal(HttpStatusCode.Forbidden, anonymous.StatusCode);

        using var authenticated = await Gateway.SendAsync(HttpMethod.Get, "/test2/status/200", "gateway.test", ("apikey", ApiKey));
        Assert.Equal(HttpStatusCode.OK, authenticated.StatusCode);
        var cookie = Assert.Single(SessionGateway.SetCookies(authenticated));
        Assert.Equal("da_cookie", cookie.Split('=', 2)[0]);
        var parts = cookie.Split("; ");
        Assert.Equal("SameSite=Lax", parts[2]);
        Assert.Equal(3, parts.Length);

        using var withCookie = await Gateway.SendAsync(HttpMethod.Get, "/test2/status/200", "gateway.test", ("cookie", cookie));
        Assert.Equal(HttpStatusCode.OK, withCookie.StatusCode);
    }

    [Fact(DisplayName = "plugin attaches Set-Cookie with max-age/expiry when cookie_persistent is true")]
    public async Task Attaches_persistent_cookie()
    {
        using var response = await Gateway.SendAsync(HttpMethod.Get, "/test5/status/200", "httpbin.test", ("apikey", ApiKey));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookies = SessionGateway.SetCookies(response);
        Assert.Equal("session", cookies[0].Split('=', 2)[0]);
        var parts = cookies[1].Split("; ");
        Assert.Equal("Path=/", parts[1]);
        Assert.Equal("SameSite=Strict", parts[2]);
        Assert.Equal("Secure", parts[3]);
        Assert.Equal("HttpOnly", parts[4]);
        Assert.Matches("^Expires=(.*)", parts[5]);
        Assert.Equal($"Max-Age={SessionAccessGateway.RememberRollingTimeout}", parts[6]);
    }

    [Fact(DisplayName = "consumer headers are set correctly on request")]
    public async Task Sets_consumer_headers()
    {
        using var authenticated = await Gateway.SendAsync(HttpMethod.Get, "/headers", "gateway.test", ("apikey", ApiKey));
        Assert.Equal(HttpStatusCode.OK, authenticated.StatusCode);
        var cookie = Assert.Single(SessionGateway.SetCookies(authenticated));

        using var response = await Gateway.SendAsync(HttpMethod.Get, "/headers", "gateway.test", ("cookie", cookie));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var headers = await SessionGateway.UpstreamHeadersAsync(response);
        Assert.Equal(ConsumerId, headers["x-consumer-id"]?.GetValue<string>());
        Assert.Equal("coop", headers["x-consumer-username"]?.GetValue<string>());
        Assert.Equal(CredentialId, headers["x-credential-identifier"]?.GetValue<string>());
        Assert.Null(headers["x-anonymous-consumer"]);
        Assert.Null(headers["x-consumer-custom-id"]);
        Assert.Null(headers["x-authenticated-groups"]);
    }
}
