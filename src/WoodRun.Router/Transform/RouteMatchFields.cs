using WoodRun.Core.Entities;

namespace WoodRun.Router.Transform;

public sealed record RouteMatchFields
{
    public string Id { get; init; } = "";

    public string? OriginalId { get; init; }

    public IReadOnlyList<string> Protocols { get; init; } = [];

    public IReadOnlyList<string>? Snis { get; init; }

    public IReadOnlyList<RouteEndpoint>? Sources { get; init; }

    public IReadOnlyList<RouteEndpoint>? Destinations { get; init; }

    public IReadOnlyList<string>? Methods { get; init; }

    public IReadOnlyList<string>? Hosts { get; init; }

    public IReadOnlyList<string>? Paths { get; init; }

    public IReadOnlyList<KeyValuePair<string, IReadOnlyList<string>>>? Headers { get; init; }

    public string? Expression { get; init; }

    public long? Priority { get; init; }

    public long? RegexPriority { get; init; }

    public bool IsStream => Protocols.Count > 0 && Protocols[0] is "tcp" or "udp" or "tls" or "tls_passthrough";

    public static RouteMatchFields From(Route route)
    {
        ArgumentNullException.ThrowIfNull(route);
        return new RouteMatchFields
        {
            Id = route.Id,
            Protocols = [.. route.Protocols.Select(ProtocolNames.Of)],
            Snis = route.Snis,
            Sources = route.Sources,
            Destinations = route.Destinations,
            Methods = route.Methods,
            Hosts = route.Hosts,
            Paths = route.Paths,
            Headers = route.Headers?.ToList(),
            Expression = route.Expression,
            Priority = route.Priority,
            RegexPriority = route.RegexPriority,
        };
    }
}
