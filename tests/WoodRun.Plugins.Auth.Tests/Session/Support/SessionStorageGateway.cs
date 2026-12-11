namespace WoodRun.Plugins.Auth.Tests.Session.Support;

public sealed class SessionStorageGateway : IAsyncLifetime
{
    private const string Headers = """["id","timeout","audience","subject"]""";

    internal SessionClock Clock { get; } = new(1796889600);

    internal SessionMemoryStore Store { get; private set; } = null!;

    internal SessionGateway Gateway { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Store = new SessionMemoryStore(Clock);
        Gateway = await SessionGateway.StartAsync(
            static port => SessionDeclarations.Config(
                port,
                SessionDeclarations.Route("route1", "/test1", "gateway.test", Session("""
                    "secret":"ultra top secret session"
                    """)),
                SessionDeclarations.Route("route2", "/test2", "gateway.test", Session("""
                    "secret":"super secret session secret","rolling_timeout":4
                    """)),
                SessionDeclarations.Route("route3", "/headers", "gateway.test", Session("""
                    "secret":"ultra top secret session"
                    """), SessionDeclarations.Groups("beatles", "ramones")),
                SessionDeclarations.Route("route4", "/metadata1", "metadata1.test", Session("""
                    "store_metadata":true,"secret":"ultra top secret session"
                    """)),
                SessionDeclarations.Route("route5", "/hash_subject", "hash-subject.test", Session("""
                    "hash_subject":true,"store_metadata":true,"secret":"ultra top secret session"
                    """))),
            Store,
            Clock);
    }

    public async ValueTask DisposeAsync() => await Gateway.DisposeAsync();

    private static string Session(string settings) =>
        SessionDeclarations.SessionPlugin($$"""{"storage":"woodrun",{{settings}},"response_headers":{{Headers}}}""");
}
