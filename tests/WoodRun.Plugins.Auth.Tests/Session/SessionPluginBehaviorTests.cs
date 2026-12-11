using System.Net;
using WoodRun.Plugins.Auth.Tests.Session.Support;
using static WoodRun.Plugins.Auth.Tests.Session.Support.SessionDeclarations;

namespace WoodRun.Plugins.Auth.Tests.Session;

public sealed class SessionPluginBehaviorTests
{
    private const string Expired = "session=; Path=/; SameSite=Strict; Secure; HttpOnly; Expires=Thu, 01 Jan 1970 00:00:01 GMT; Max-Age=0";

    [Fact]
    public async Task Logout_expires_the_cookie_and_answers_without_proxying()
    {
        await using var gateway = await StartAsync(new SessionClock(1796889600), SessionPlugin("""{"response_headers":["id"]}"""));
        var cookie = await LoginAsync(gateway);

        using var logout = await gateway.SendAsync(HttpMethod.Post, "/s?session_logout", "gateway.test", ("cookie", cookie));

        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        Assert.Equal([Expired], SessionGateway.SetCookies(logout));
        Assert.Equal("", await logout.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Without_a_database_the_database_storage_issues_cookies_it_cannot_read()
    {
        await using var gateway = await StartAsync(new SessionClock(1796889600), SessionPlugin("""{"storage":"woodrun"}"""));
        var cookie = await LoginAsync(gateway);

        Assert.Equal("session=".Length + 110, cookie.Split(';')[0].Length);
        using var response = await gateway.SendAsync(HttpMethod.Get, "/s", "gateway.test", ("cookie", cookie));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Idle_sessions_are_touched_after_a_minute_and_expire_after_the_idling_timeout()
    {
        var clock = new SessionClock(1796889600);
        await using var gateway = await StartAsync(clock, SessionPlugin("""{"idling_timeout":120}"""));
        var cookie = await LoginAsync(gateway);

        clock.Advance(TimeSpan.FromSeconds(61));
        using var touched = await gateway.SendAsync(HttpMethod.Get, "/s", "gateway.test", ("cookie", cookie));
        var renewed = Assert.Single(SessionGateway.SetCookies(touched));
        Assert.Equal(cookie[..90], renewed[..90]);
        Assert.NotEqual(cookie, renewed);

        clock.Advance(TimeSpan.FromSeconds(100));
        using var stale = await gateway.SendAsync(HttpMethod.Get, "/s", "gateway.test", ("cookie", cookie));
        using var fresh = await gateway.SendAsync(HttpMethod.Get, "/s", "gateway.test", ("cookie", renewed));
        Assert.Equal(HttpStatusCode.Forbidden, stale.StatusCode);
        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);
    }

    [Fact]
    public async Task Session_headers_reach_the_service_and_the_client()
    {
        await using var gateway = await StartAsync(new SessionClock(1796889600), SessionPlugin("""{"request_headers":["subject","audience","absolute-timeout"],"response_headers":["timeout","rolling-timeout"]}"""));
        var cookie = await LoginAsync(gateway);

        using var response = await gateway.SendAsync(HttpMethod.Get, "/s", "gateway.test", ("cookie", cookie));

        var headers = await SessionGateway.UpstreamHeadersAsync(response);
        Assert.Equal("coop", headers["session-subject"]?.GetValue<string>());
        Assert.Equal("default", headers["session-audience"]?.GetValue<string>());
        Assert.Equal("86400", headers["session-absolute-timeout"]?.GetValue<string>());
        Assert.Equal("900", SessionGateway.Header(response, "Session-Timeout"));
        Assert.Equal("3600", SessionGateway.Header(response, "Session-Rolling-Timeout"));
    }

    [Fact]
    public async Task A_cookie_for_another_audience_keeps_both_audiences()
    {
        var clock = new SessionClock(1796889600);
        await using var gateway = await SessionGateway.StartAsync(
            port => Config(port, Route("first", "/a", "gateway.test", SessionPlugin("""{"secret":"shared","audience":"first"}""")), Route("second", "/b", "gateway.test", SessionPlugin("""{"secret":"shared","audience":"second"}"""))),
            clock: clock);
        using var first = await gateway.SendAsync(HttpMethod.Get, "/a", "gateway.test", ("apikey", ApiKey));
        var firstCookie = Assert.Single(SessionGateway.SetCookies(first));

        using var second = await gateway.SendAsync(HttpMethod.Get, "/b", "gateway.test", ("apikey", ApiKey), ("cookie", firstCookie));
        var both = Assert.Single(SessionGateway.SetCookies(second));

        using var backToFirst = await gateway.SendAsync(HttpMethod.Get, "/a", "gateway.test", ("cookie", both));
        using var backToSecond = await gateway.SendAsync(HttpMethod.Get, "/b", "gateway.test", ("cookie", both));
        Assert.Equal(HttpStatusCode.OK, backToFirst.StatusCode);
        Assert.Equal(HttpStatusCode.OK, backToSecond.StatusCode);
        Assert.Empty(SessionGateway.SetCookies(backToSecond));
    }

    [Fact]
    public async Task Session_cookies_are_added_next_to_the_service_cookies()
    {
        var clock = new SessionClock(1796889600);
        await using var gateway = await StartAsync(clock, SessionPlugin("""{"rolling_timeout":4}"""));
        using var login = await gateway.SendAsync(HttpMethod.Get, "/s/set-cookie", "gateway.test", ("apikey", ApiKey));
        var cookies = SessionGateway.SetCookies(login);
        Assert.Equal(2, cookies.Count);
        Assert.Equal(SessionUpstream.UpstreamCookie, cookies[0]);

        clock.Advance(TimeSpan.FromSeconds(4));
        using var renewed = await gateway.SendAsync(HttpMethod.Get, "/s/set-cookie", "gateway.test", ("cookie", cookies[1]));

        Assert.Equal(HttpStatusCode.OK, renewed.StatusCode);
        var renewedCookies = SessionGateway.SetCookies(renewed);
        Assert.Contains(SessionUpstream.UpstreamCookie, renewedCookies);
        Assert.Contains(renewedCookies, static cookie => cookie.StartsWith("session=", StringComparison.Ordinal));
    }

    private static Task<SessionGateway> StartAsync(SessionClock clock, string session) =>
        SessionGateway.StartAsync(port => Config(port, Route("route", "/s", "gateway.test", session)), clock: clock);

    private static async Task<string> LoginAsync(SessionGateway gateway)
    {
        using var response = await gateway.SendAsync(HttpMethod.Get, "/s", "gateway.test", ("apikey", ApiKey));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Assert.Single(SessionGateway.SetCookies(response));
    }
}
