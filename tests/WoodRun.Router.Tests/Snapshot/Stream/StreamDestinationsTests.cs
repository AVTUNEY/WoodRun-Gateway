using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;
using static WoodRun.Router.Tests.Snapshot.Stream.StreamRoutes;

namespace WoodRun.Router.Tests.Snapshot.Stream;

public sealed class StreamDestinationsTests
{
    private const string Tcp = StreamRouterSnapshot.TcpScheme;

    private static readonly Route[] _useCase =
    [
        Route(1, [Protocol.Tcp]) with { Destinations = [Ip("127.0.0.1"), Ip("127.0.0.2")] },
        Route(2, [Protocol.Tcp]) with { Destinations = [Port(65001), Port(65002)] },
        Route(3, [Protocol.Tcp]) with { Destinations = [Ip("127.168.0.0/8")] },
        Route(4, [Protocol.Tcp]) with { Destinations = [Ip("127.0.0.1", 65001)] },
        Route(5, [Protocol.Tcp]) with { Destinations = [Ip("127.0.0.2", 65300), Ip("127.168.0.0/16", 65301)] },
    ];

    [Theory(DisplayName = "[dst_ip]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_destination_ip(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[0], router.Execute(Request(Tcp, destinationIp: "127.0.0.1")));
        AssertMatches(_useCase[0], router.Execute(Request(Tcp, destinationIp: "127.0.0.1")));
    }

    [Theory(DisplayName = "[dst_port]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_destination_port(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[1], router.Execute(Request(Tcp, destinationIp: "127.0.0.3", destinationPort: 65001)));
    }

    [Theory(DisplayName = "[dst_ip] range match")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_destination_ip_range(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[2], router.Execute(Request(Tcp, destinationIp: "127.168.0.1")));
    }

    [Theory(DisplayName = "[dst_ip] + [dst_port]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_destination_ip_and_port(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[3], router.Execute(Request(Tcp, destinationIp: "127.0.0.1", destinationPort: 65001)));
    }

    [Theory(DisplayName = "[dst_ip] range match + [dst_port]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Matches_destination_ip_range_and_port(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        AssertMatches(_useCase[4], router.Execute(Request(Tcp, destinationIp: "127.168.10.1", destinationPort: 65301)));
    }

    [Theory(DisplayName = "[dst_ip] no match")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Does_not_match_unknown_destination(RouterFlavor flavor)
    {
        var router = BuildRouter(flavor, _useCase);

        Assert.Null(router.Execute(Request(Tcp, destinationIp: "10.0.0.1")));
        Assert.Null(router.Execute(Request(Tcp, destinationIp: "10.0.0.2", destinationPort: 65301)));
    }
}
