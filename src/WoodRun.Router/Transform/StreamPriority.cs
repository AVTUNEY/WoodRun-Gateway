using WoodRun.Core.Entities;

namespace WoodRun.Router.Transform;

internal static class StreamPriority
{
    private const ulong SniBit = 1UL << 61;
    private const ulong IpBit = 1UL << 3;
    private const ulong PortBit = 1UL << 2;
    private const ulong CidrBit = 1UL;
    private const int SourceShift = 4;

    public static ulong Of(RouteMatchFields route)
    {
        var weight = route.Snis is { Count: > 0 } || (route.Sources is { Count: > 0 } && route.Destinations is { Count: > 0 }) ? SniBit : 0;
        return weight | (IpWeight(route.Sources) << SourceShift) | IpWeight(route.Destinations);
    }

    private static ulong IpWeight(IReadOnlyList<RouteEndpoint>? endpoints)
    {
        var weight = 0UL;
        foreach (var endpoint in endpoints ?? [])
        {
            if (endpoint.Ip is { } ip)
            {
                weight |= ip.Contains('/', StringComparison.Ordinal) ? CidrBit : IpBit;
            }

            if (endpoint.Port is not null)
            {
                weight |= PortBit;
            }
        }

        return weight;
    }
}
