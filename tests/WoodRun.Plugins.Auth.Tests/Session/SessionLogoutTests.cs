using WoodRun.Plugins.Auth.Session;
using WoodRun.Plugins.Auth.Tests.Session.Support;

namespace WoodRun.Plugins.Auth.Tests.Session;

public sealed class SessionLogoutTests
{
    private const string Argument = "session_logout";
    private const string Form = "application/x-www-form-urlencoded";

    [Fact(DisplayName = "logs out with GET request")]
    public async Task Logs_out_with_get() =>
        Assert.True(await LogoutAsync("GET", new SessionConfig { LogoutMethods = ["GET", "POST"], LogoutQueryArg = Argument }));

    [Fact(DisplayName = "logs out with POST request with body")]
    public async Task Logs_out_with_post_body() =>
        Assert.True(await LogoutAsync("POST", new SessionConfig { LogoutMethods = ["POST"], LogoutQueryArg = null, LogoutPostArg = Argument, ReadBodyForLogout = true }));

    [Fact(DisplayName = "doesn't log out with POST request with body (by default)")]
    public async Task Ignores_post_body_by_default() =>
        Assert.False(await LogoutAsync("POST", new SessionConfig { LogoutMethods = ["POST"], LogoutQueryArg = null, LogoutPostArg = Argument, ReadBodyForLogout = null }));

    [Fact(DisplayName = "doesn't log out with POST request with body (read_body_for_logout=false)")]
    public async Task Ignores_post_body_when_disabled() =>
        Assert.False(await LogoutAsync("POST", new SessionConfig { LogoutMethods = ["POST"], LogoutQueryArg = null, LogoutPostArg = Argument, ReadBodyForLogout = false }));

    [Fact(DisplayName = "logs out with DELETE request with body")]
    public async Task Logs_out_with_delete_body() =>
        Assert.True(await LogoutAsync("DELETE", new SessionConfig { LogoutMethods = ["DELETE"], LogoutQueryArg = null, LogoutPostArg = Argument, ReadBodyForLogout = true }));

    [Fact(DisplayName = "doesn't log out with DELETE request with body (by default)")]
    public async Task Ignores_delete_body_by_default() =>
        Assert.False(await LogoutAsync("DELETE", new SessionConfig { LogoutMethods = ["DELETE"], LogoutQueryArg = null, LogoutPostArg = Argument, ReadBodyForLogout = null }));

    [Fact(DisplayName = "doesn't log out with DELETE request with body (read_body_for_logout=false)")]
    public async Task Ignores_delete_body_when_disabled() =>
        Assert.False(await LogoutAsync("DELETE", new SessionConfig { LogoutMethods = ["DELETE"], LogoutQueryArg = null, LogoutPostArg = Argument, ReadBodyForLogout = false }));

    [Fact(DisplayName = "logs out with DELETE request with query params")]
    public async Task Logs_out_with_delete_query() =>
        Assert.True(await LogoutAsync("DELETE", new SessionConfig { LogoutMethods = ["DELETE"], LogoutQueryArg = Argument }));

    [Fact(DisplayName = "does not logout with GET requests when method is not allowed")]
    public async Task Ignores_get_when_not_allowed() =>
        Assert.False(await LogoutAsync("GET", new SessionConfig { LogoutMethods = ["DELETE"], LogoutQueryArg = Argument }));

    [Fact(DisplayName = "does not logout with POST requests when method is not allowed")]
    public async Task Ignores_post_when_not_allowed() =>
        Assert.False(await LogoutAsync("POST", new SessionConfig { LogoutMethods = ["DELETE"], LogoutQueryArg = null, LogoutPostArg = Argument }));

    [Theory]
    [InlineData("?session_logout", true)]
    [InlineData("?session_logout=", true)]
    [InlineData("?session_logout=false", true)]
    [InlineData("?other=1", false)]
    public async Task Any_logout_query_argument_counts(string query, bool expected) =>
        Assert.Equal(expected, await SessionLogout.IsRequestedAsync(SessionRequests.Context("POST", query: query), new SessionConfig()));

    [Theory]
    [InlineData("""{"session_logout":false}""", "application/json", false)]
    [InlineData("""{"session_logout":null}""", "application/json", true)]
    [InlineData("""{"session_logout":""}""", "application/json", true)]
    [InlineData("other=1", Form, false)]
    public async Task Body_argument_truthiness_follows_the_reference(string body, string contentType, bool expected) =>
        Assert.Equal(expected, await SessionLogout.IsRequestedAsync(
            SessionRequests.Context("POST", body: body, contentType: contentType),
            new SessionConfig { ReadBodyForLogout = true }));

    [Fact]
    public async Task Without_logout_methods_nothing_logs_out() =>
        Assert.False(await SessionLogout.IsRequestedAsync(SessionRequests.Context("POST", query: "?session_logout=1"), new SessionConfig { LogoutMethods = null }));

    private static ValueTask<bool> LogoutAsync(string method, SessionConfig config) =>
        SessionLogout.IsRequestedAsync(SessionRequests.Context(method, query: "?session_logout=true", body: "session_logout=true", contentType: Form), config);
}
