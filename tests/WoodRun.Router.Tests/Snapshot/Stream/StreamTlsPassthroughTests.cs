using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;
using static WoodRun.Router.Tests.Snapshot.Stream.StreamRoutes;

namespace WoodRun.Router.Tests.Snapshot.Stream;

public sealed class StreamTlsPassthroughTests
{
    private const string ComSni = "www.example.com";
    private const string OrgSni = "www.example.org";

    [Theory(DisplayName = "[#stream SNI-based routing does work using tls_passthrough]")]
    [MemberData(nameof(AtcFlavors), MemberType = typeof(StreamRoutes))]
    public void Routes_tls_passthrough_by_sni(RouterFlavor flavor)
    {
        Route[] useCase =
        [
            Route(1, [Protocol.TlsPassthrough]) with { Snis = [ComSni], PreserveHost = true },
            Route(2, [Protocol.TlsPassthrough]) with { Snis = [OrgSni], PreserveHost = true },
        ];
        var router = BuildRouter(flavor, useCase);

        var comMatch = router.Execute(Request(StreamRouterSnapshot.SchemeFor(udp: false, ComSni), sni: ComSni));
        var orgMatch = router.Execute(Request(StreamRouterSnapshot.SchemeFor(udp: false, OrgSni), sni: OrgSni));

        AssertMatches(useCase[0], comMatch);
        Assert.Equal(ComSni, comMatch.UpstreamHost);
        AssertMatches(useCase[1], orgMatch);
        Assert.Equal(OrgSni, orgMatch.UpstreamHost);
    }
}
