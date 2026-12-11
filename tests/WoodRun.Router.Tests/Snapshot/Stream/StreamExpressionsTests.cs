using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;
using static WoodRun.Router.Tests.Snapshot.Stream.StreamRoutes;

namespace WoodRun.Router.Tests.Snapshot.Stream;

public sealed class StreamExpressionsTests
{
    private const int ExpressionPriority = 100;
    private const int ConnectionPort = 1000;

    private static readonly Service _tcpService = InvalidService with { Protocol = Protocol.Tcp };

    private static readonly Route[] _useCase =
    [
        Route(1, [Protocol.Tls]) with { Expression = "tls.sni == \"www.example.com\"", Priority = ExpressionPriority },
        Route(2, [Protocol.TlsPassthrough]) with { Expression = "tls.sni == \"www.example.org\"", Priority = ExpressionPriority },
    ];

    [Fact(DisplayName = "exec() should match tls with tls.sni")]
    public void Matches_tls_with_sni()
    {
        var match = BuildRouter().Execute(TlsRequest("www.example.com"));

        AssertMatches(_useCase[0], match);
    }

    [Fact(DisplayName = "exec() should match tls_passthrough with tls.sni")]
    public void Matches_tls_passthrough_with_sni()
    {
        var match = BuildRouter().Execute(TlsRequest("www.example.org"));

        AssertMatches(_useCase[1], match);
    }

    private static StreamRouterSnapshot BuildRouter()
    {
        var bindings = _useCase.Select(static route => new RouteBinding(route, _tcpService));
        var router = StreamRouterSnapshot.Build(bindings, RouterFlavor.Expressions);
        Assert.Empty(router.Errors);
        return router;
    }

    private static RouteRequest TlsRequest(string sni) =>
        Request(StreamRouterSnapshot.SchemeFor(udp: false, sni), sourcePort: ConnectionPort, destinationPort: ConnectionPort, sni: sni);
}
