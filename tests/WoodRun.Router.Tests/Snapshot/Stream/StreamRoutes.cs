using System.Diagnostics.CodeAnalysis;
using System.Net;
using WoodRun.Core;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;

namespace WoodRun.Router.Tests.Snapshot.Stream;

internal static class StreamRoutes
{
    private const string RouteIdPrefix = "e8fb37f1-102d-461e-9c51-6608a6bb810";
    private const int DefaultHttpsRedirectStatusCode = 426;
    private const int DefaultServicePort = 80;

    public static Service InvalidService { get; } = new()
    {
        Id = "a7a4b5a6-3f1b-4c0e-9d1e-0b6c7a8f9e01",
        Name = "service-invalid",
        Protocol = Protocol.Http,
        Host = "service-invalid",
        Port = DefaultServicePort,
        Enabled = true,
    };

    public static TheoryData<RouterFlavor> AllFlavors() =>
        [RouterFlavor.Traditional, RouterFlavor.TraditionalCompatible, RouterFlavor.Expressions];

    public static TheoryData<RouterFlavor> AtcFlavors() =>
        [RouterFlavor.TraditionalCompatible, RouterFlavor.Expressions];

    public static string RouteId(int number) => RouteIdPrefix + number;

    public static Route Route(int number, IReadOnlyList<Protocol> protocols) => new()
    {
        Id = RouteId(number),
        Protocols = protocols,
        HttpsRedirectStatusCode = DefaultHttpsRedirectStatusCode,
        StripPath = true,
        PreserveHost = false,
        RequestBuffering = true,
        ResponseBuffering = true,
    };

    public static RouteEndpoint Ip(string ip, int? port = null) => new() { Ip = ip, Port = port };

    public static RouteEndpoint Port(int port) => new() { Port = port };

    public static StreamRouterSnapshot BuildRouter(RouterFlavor flavor, IReadOnlyList<Route> routes)
    {
        var bindings = routes.Select(static route => new RouteBinding(route, InvalidService));
        var router = StreamRouterSnapshot.Build(bindings, flavor);
        Assert.Empty(router.Errors);
        return router;
    }

    public static RouteRequest Request(
        string scheme,
        string? sourceIp = null,
        int? sourcePort = null,
        string? destinationIp = null,
        int? destinationPort = null,
        string? sni = null) => new()
        {
            Uri = "/",
            Scheme = scheme,
            SourceIp = sourceIp is null ? null : IPAddress.Parse(sourceIp),
            SourcePort = sourcePort,
            DestinationIp = destinationIp is null ? null : IPAddress.Parse(destinationIp),
            DestinationPort = destinationPort,
            Sni = sni,
        };

    public static void AssertMatches(Route expected, [NotNull] RouteMatch? match)
    {
        Assert.NotNull(match);
        Assert.Same(expected, match.Route);
    }
}
