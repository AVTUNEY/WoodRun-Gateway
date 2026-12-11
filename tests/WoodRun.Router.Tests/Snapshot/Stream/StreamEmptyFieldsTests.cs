using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Transform;
using static WoodRun.Router.Tests.Snapshot.Stream.StreamRoutes;

namespace WoodRun.Router.Tests.Snapshot.Stream;

public sealed class StreamEmptyFieldsTests
{
    private static readonly Route _useCase = Route(1, [Protocol.Tls]) with
    {
        Snis = ["www.example.org"],
        Sources = [Ip("127.0.0.1")],
    };

    public static TheoryData<bool> EmptyValues() => [true, false];

    [Theory(DisplayName = "empty snis")]
    [MemberData(nameof(EmptyValues))]
    public void Empty_snis(bool emptyList)
    {
        var route = _useCase with { Snis = Empty<string>(emptyList) };

        AssertExpressionAndRouter(route, "(net.src.ip == 127.0.0.1)");
    }

    [Theory(DisplayName = "empty snis and src cidr")]
    [MemberData(nameof(EmptyValues))]
    public void Empty_snis_and_source_cidr(bool emptyList)
    {
        var route = _useCase with { Snis = Empty<string>(emptyList), Sources = [Ip("127.168.0.1/8")] };

        AssertExpressionAndRouter(route, "(net.src.ip in 127.0.0.0/8)");
    }

    [Theory(DisplayName = "empty snis and dst cidr")]
    [MemberData(nameof(EmptyValues))]
    public void Empty_snis_and_destination_cidr(bool emptyList)
    {
        var route = _useCase with { Snis = Empty<string>(emptyList), Destinations = [Ip("192.168.0.1/16")] };

        AssertExpressionAndRouter(route, "(net.src.ip == 127.0.0.1) && (net.dst.ip in 192.168.0.0/16)");
    }

    [Theory(DisplayName = "empty sources")]
    [MemberData(nameof(EmptyValues))]
    public void Empty_sources(bool emptyList)
    {
        var route = _useCase with { Sources = Empty<RouteEndpoint>(emptyList), Destinations = [Ip("192.168.0.1/16")] };

        AssertExpressionAndRouter(route, """(net.protocol != r#"tls"# || (tls.sni == r#"www.example.org"#)) && (net.dst.ip in 192.168.0.0/16)""");
    }

    [Theory(DisplayName = "empty destinations")]
    [MemberData(nameof(EmptyValues))]
    public void Empty_destinations(bool emptyList)
    {
        var route = _useCase with { Destinations = Empty<RouteEndpoint>(emptyList) };

        AssertExpressionAndRouter(route, """(net.protocol != r#"tls"# || (tls.sni == r#"www.example.org"#)) && (net.src.ip == 127.0.0.1)""");
    }

    private static IReadOnlyList<T>? Empty<T>(bool emptyList) => emptyList ? [] : null;

    private static void AssertExpressionAndRouter(Route route, string expected)
    {
        Assert.Equal(expected, TraditionalExpression.Build(RouteMatchFields.From(route)));
        Assert.False(BuildRouter(RouterFlavor.TraditionalCompatible, [route]).IsEmpty);
    }
}
