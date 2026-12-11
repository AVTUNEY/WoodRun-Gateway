using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;
using static WoodRun.Router.Tests.Snapshot.Stream.StreamRoutes;

namespace WoodRun.Router.Tests.Snapshot.Stream;

public sealed class StreamSourcesTests
{
    private const string Tcp = StreamRouterSnapshot.TcpScheme;

    private static readonly Route[] _useCase =
    [
        Route(1, [Protocol.Tcp]) with { Sources = [Ip("127.0.0.1"), Ip("127.0.0.2")] },
        Route(2, [Protocol.Tcp]) with { Sources = [Port(65001), Port(65002)] },
        Route(3, [Protocol.Tcp]) with { Sources = [Ip("127.168.0.0/8")] },
        Route(4, [Protocol.Tcp]) with { Sources = [Ip("127.0.0.1", 65001)] },
        Route(5, [Protocol.Tcp]) with { Sources = [Ip("127.0.0.2", 65300), Ip("127.168.0.0/16", 65301)] },
    ];

    [Theory(DisplayName = "[src_ip]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_source_ip(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[0], router.Execute(Request(Tcp, sourceIp: "127.0.0.1")));
        AssertMatches(_useCase[0], router.Execute(Request(Tcp, sourceIp: "127.0.0.1")));
    }

    [Theory(DisplayName = "[src_port]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_source_port(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[1], router.Execute(Request(Tcp, sourceIp: "127.0.0.3", sourcePort: 65001)));
    }

    [Theory(DisplayName = "[src_ip] range match")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_source_ip_range(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[2], router.Execute(Request(Tcp, sourceIp: "127.168.0.1")));
    }

    [Theory(DisplayName = "[src_ip] + [src_port]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_source_ip_and_port(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[3], router.Execute(Request(Tcp, sourceIp: "127.0.0.1", sourcePort: 65001)));
    }

    [Theory(DisplayName = "[src_ip] range match + [src_port]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_source_ip_range_and_port(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[4], router.Execute(Request(Tcp, sourceIp: "127.168.10.1", sourcePort: 65301)));
    }

    [Theory(DisplayName = "[src_ip] no match")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Does_not_match_unknown_source(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        Assert.Null(router.Execute(Request(Tcp, sourceIp: "10.0.0.1")));
        Assert.Null(router.Execute(Request(Tcp, sourceIp: "10.0.0.2", sourcePort: 65301)));
    }
}
