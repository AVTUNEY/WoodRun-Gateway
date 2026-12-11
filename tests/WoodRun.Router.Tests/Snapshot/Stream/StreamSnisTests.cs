using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;
using static WoodRun.Router.Tests.Snapshot.Stream.StreamRoutes;

namespace WoodRun.Router.Tests.Snapshot.Stream;

public sealed class StreamSnisTests
{
    private const string Tcp = StreamRouterSnapshot.TcpScheme;
    private const string Http = "http";
    private const string SniHost = "sni.example.com";
    private const string LuaTraditionalRouterOnly =
        "pending upstream for traditional_compatible and expressions; it exercises the Lua traditional router, which WoodRun serves through the ATC translation (PLAN ADR-5), and its routes have no stream protocol, so the stream snapshot drops them like should_process_route does";

    private static readonly Route[] _useCase =
    [
        Route(1, []) with { Snis = ["www.example.org"] },
        Route(2, [Protocol.Http, Protocol.Https]) with { Hosts = [SniHost], Snis = [SniHost] },
        Route(3, [Protocol.Http]) with { Hosts = [SniHost] },
    ];

    private static readonly Route[] _useCaseIgnoreSni =
    [
        Route(4, [Protocol.Http, Protocol.Https]) with { Hosts = [SniHost], Snis = [SniHost] },
    ];

    [Fact(DisplayName = "[sni]", Skip = LuaTraditionalRouterOnly)]
    public void Matches_sni()
    {
        var router = BuildRouter(RouterFlavor.Traditional, _useCase);

        AssertMatches(_useCase[0], router.Execute(Request(Tcp, sni: "www.example.org")));
    }

    [Fact(DisplayName = "[sni] is ignored for http request without shadowing routes with `protocols={'http'}`. Fixes #6425", Skip = LuaTraditionalRouterOnly)]
    public void Ignores_sni_for_http_requests()
    {
        var routerIgnoreSni = BuildRouter(RouterFlavor.Traditional, _useCaseIgnoreSni);
        var router = BuildRouter(RouterFlavor.Traditional, _useCase);

        AssertMatches(_useCaseIgnoreSni[0], routerIgnoreSni.Execute(Request(Http) with { Host = SniHost }));
        AssertMatches(_useCase[2], router.Execute(Request(Http) with { Host = SniHost }));
    }
}
