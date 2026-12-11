using System.Net;
using WoodRun.Plugins.Auth.Tests.Session.Support;
using static WoodRun.Plugins.Auth.Tests.Session.Support.SessionDeclarations;

namespace WoodRun.Plugins.Auth.Tests.Session;

public sealed class SessionAccessGroupsTests(SessionAccessGateway fixture) : IClassFixture<SessionAccessGateway>
{
    [Fact(DisplayName = "groups are retrieved from session and headers are set")]
    public async Task Groups_come_from_the_session()
    {
        using var authenticated = await fixture.Gateway.SendAsync(HttpMethod.Get, "/headers", "mockbin.test", ("apikey", ApiKey));
        Assert.Equal(HttpStatusCode.OK, authenticated.StatusCode);
        var cookie = Assert.Single(SessionGateway.SetCookies(authenticated));

        using var response = await fixture.Gateway.SendAsync(HttpMethod.Get, "/headers", "mockbin.test", ("cookie", cookie));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var headers = await SessionGateway.UpstreamHeadersAsync(response);
        Assert.Equal("agents, doubleagents", headers["x-authenticated-groups"]?.GetValue<string>());
    }
}
