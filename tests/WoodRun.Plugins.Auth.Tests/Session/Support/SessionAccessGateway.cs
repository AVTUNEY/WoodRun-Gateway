namespace WoodRun.Plugins.Auth.Tests.Session.Support;

public sealed class SessionAccessGateway : IAsyncLifetime
{
    public const int RememberRollingTimeout = 3600;

    internal SessionGateway Gateway { get; private set; } = null!;

    public async ValueTask InitializeAsync() =>
        Gateway = await SessionGateway.StartAsync(static port => SessionDeclarations.Config(
            port,
            SessionDeclarations.Route("route1", "/test1", "gateway.test", SessionDeclarations.SessionPlugin()),
            SessionDeclarations.Route("route2", "/test2", "gateway.test", SessionDeclarations.SessionPlugin("""{"cookie_name":"da_cookie","cookie_same_site":"Lax","cookie_http_only":false,"cookie_secure":false}""")),
            SessionDeclarations.Route("route3", "/headers", "gateway.test", SessionDeclarations.SessionPlugin()),
            SessionDeclarations.Route("route4", "/headers", "mockbin.test", SessionDeclarations.SessionPlugin(), SessionDeclarations.Groups("agents", "doubleagents")),
            SessionDeclarations.Route("route5", "/test5", "httpbin.test", SessionDeclarations.SessionPlugin($$"""{"remember_rolling_timeout":{{RememberRollingTimeout}},"remember":true}"""))));

    public async ValueTask DisposeAsync() => await Gateway.DisposeAsync();
}
