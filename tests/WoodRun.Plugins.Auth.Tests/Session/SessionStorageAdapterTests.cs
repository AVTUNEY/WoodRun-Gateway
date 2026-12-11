using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using WoodRun.Plugins.Auth.Tests.Session.Support;
using static WoodRun.Plugins.Auth.Tests.Session.Support.SessionDeclarations;

namespace WoodRun.Plugins.Auth.Tests.Session;

public sealed class SessionStorageAdapterTests(SessionStorageGateway fixture) : IClassFixture<SessionStorageGateway>
{
    private static readonly TimeSpan _twoSeconds = TimeSpan.FromSeconds(2);

    private SessionGateway Gateway => fixture.Gateway;

    [Fact(DisplayName = "database adapter stores consumer")]
    public async Task Stores_the_consumer()
    {
        var (cookie, sid) = await LoginAsync("/test1/status/200", "gateway.test");
        fixture.Clock.Advance(_twoSeconds);

        await AssertStatusAsync(HttpStatusCode.OK, "/test1/status/200", cookie);
        await AssertStatusAsync(HttpStatusCode.OK, "/test1/status/200", cookie);

        var row = await fixture.Store.FindAsync(sid, TestContext.Current.CancellationToken);
        Assert.Equal(sid, row?.SessionId);
    }

    [Fact(DisplayName = "renews cookie")]
    public async Task Renews_the_cookie()
    {
        var (cookie, _) = await LoginAsync("/test2/status/200", "gateway.test");
        fixture.Clock.Advance(_twoSeconds);
        await AssertStatusAsync(HttpStatusCode.OK, "/test2/status/200", cookie);

        var renewed = false;
        for (var attempt = 0; attempt < 7; attempt++)
        {
            using var response = await Gateway.SendAsync(HttpMethod.Get, "/test2/status/200", "gateway.test", ("cookie", cookie));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var setCookies = SessionGateway.SetCookies(response);
            renewed |= setCookies.Count > 0;
            cookie = setCookies.Count > 0 ? setCookies[0] : cookie;
            fixture.Clock.Advance(TimeSpan.FromMilliseconds(500));
        }

        Assert.True(renewed);
    }

    [Fact(DisplayName = "destroys session on logout")]
    public async Task Destroys_the_session_on_logout()
    {
        var (cookie, sid) = await LoginAsync("/test2/status/200", "gateway.test");
        fixture.Clock.Advance(_twoSeconds);
        await AssertStatusAsync(HttpStatusCode.OK, "/test2/status/200", cookie);
        Assert.NotNull(await fixture.Store.FindAsync(sid, TestContext.Current.CancellationToken));

        using var logout = await Gateway.SendAsync(HttpMethod.Delete, "/test2/status/200?session_logout=true", "gateway.test", ("cookie", cookie));

        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        Assert.Null(await fixture.Store.FindAsync(sid, TestContext.Current.CancellationToken));
    }

    [Fact(DisplayName = "stores authenticated_groups")]
    public async Task Stores_authenticated_groups()
    {
        var (cookie, _) = await LoginAsync("/headers", "gateway.test");
        fixture.Clock.Advance(_twoSeconds);

        using var response = await Gateway.SendAsync(HttpMethod.Get, "/headers", "gateway.test", ("cookie", cookie));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var headers = await SessionGateway.UpstreamHeadersAsync(response);
        Assert.Equal("beatles, ramones", headers["x-authenticated-groups"]?.GetValue<string>());
    }

    [Fact(DisplayName = "store metadata")]
    public async Task Stores_metadata()
    {
        using var response = await Gateway.SendAsync(HttpMethod.Get, "/metadata1", "metadata1.test", ("apikey", ApiKey));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sid = SessionGateway.Header(response, "Session-Id");
        var audience = Encode(SessionGateway.Header(response, "Session-audience")!);
        var subject = Encode(SessionGateway.Header(response, "Session-subject")!);
        fixture.Clock.Advance(_twoSeconds);

        var metadata = Assert.Single(await fixture.Store.FindMetadataAsync(audience, subject, TestContext.Current.CancellationToken));

        Assert.Equal(sid, metadata.Sid);
    }

    [Fact(DisplayName = "store metadata with hash_subject")]
    public async Task Stores_metadata_with_a_hashed_subject()
    {
        using var response = await Gateway.SendAsync(HttpMethod.Get, "/hash_subject", "hash-subject.test", ("apikey", ApiKey));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sid = SessionGateway.Header(response, "Session-Id");
        var audience = Encode(SessionGateway.Header(response, "Session-audience")!);
        var subject = Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(SessionGateway.Header(response, "Session-subject")!)).AsSpan(0, 16));
        fixture.Clock.Advance(_twoSeconds);

        var metadata = Assert.Single(await fixture.Store.FindMetadataAsync(audience, subject, TestContext.Current.CancellationToken));

        Assert.Equal(subject, metadata.Subject);
        Assert.Equal(audience, metadata.Audience);
        Assert.Equal(sid, metadata.Sid);
    }

    private async Task<(string Cookie, string Sid)> LoginAsync(string path, string host)
    {
        await AssertStatusAsync(HttpStatusCode.Forbidden, path, null, host);
        using var response = await Gateway.SendAsync(HttpMethod.Get, path, host, ("apikey", ApiKey));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (Assert.Single(SessionGateway.SetCookies(response)), SessionGateway.Header(response, "Session-Id")!);
    }

    private async Task AssertStatusAsync(HttpStatusCode expected, string path, string? cookie, string host = "gateway.test")
    {
        using var response = cookie is null
            ? await Gateway.SendAsync(HttpMethod.Get, path, host)
            : await Gateway.SendAsync(HttpMethod.Get, path, host, ("cookie", cookie));
        Assert.Equal(expected, response.StatusCode);
    }

    private static string Encode(string value) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(value));
}
