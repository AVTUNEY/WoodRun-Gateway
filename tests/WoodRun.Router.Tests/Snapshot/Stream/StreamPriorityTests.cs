using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;
using static WoodRun.Router.Tests.Snapshot.Stream.StreamRoutes;

namespace WoodRun.Router.Tests.Snapshot.Stream;

public sealed class StreamPriorityTests
{
    private const string Tcp = StreamRouterSnapshot.TcpScheme;
    private const string Sni = "www.example.org";
    private const string SourceIp = "127.0.0.1";
    private const string DestinationIp = "172.168.0.1";

    [Theory(DisplayName = "[sni] has higher priority than [src] or [dst]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Sni_wins_over_source_or_destination(RouterFlavor flavor)
    {
        Route[] useCase =
        [
            Route(1, [Protocol.Tls]) with { Snis = [Sni] },
            Route(2, [Protocol.Tls]) with { Sources = [Ip(SourceIp)] },
            Route(3, [Protocol.Tls]) with { Destinations = [Ip(DestinationIp)] },
        ];
        var router = BuildRouter(flavor, useCase);

        AssertMatches(useCase[0], router.Execute(Request(Tcp, sourceIp: SourceIp, sni: Sni)));
        AssertMatches(useCase[0], router.Execute(Request(Tcp, destinationIp: DestinationIp, sni: Sni)));
    }

    [Theory(DisplayName = "[src] + [dst] has higher priority than [sni]")]
    [MemberData(nameof(AllFlavors), MemberType = typeof(StreamRoutes))]
    public void Source_and_destination_win_over_sni(RouterFlavor flavor)
    {
        Route[] useCase =
        [
            Route(1, [Protocol.Tls]) with { Snis = [Sni] },
            Route(2, [Protocol.Tls]) with { Sources = [Ip(SourceIp)], Destinations = [Ip(DestinationIp)] },
        ];
        var router = BuildRouter(flavor, useCase);

        AssertMatches(useCase[1], router.Execute(Request(Tcp, sourceIp: SourceIp, destinationIp: DestinationIp, sni: Sni)));
    }
}
