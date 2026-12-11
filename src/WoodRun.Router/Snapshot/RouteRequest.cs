using System.Net;

namespace WoodRun.Router.Snapshot;

public sealed record RouteRequest
{
    public string Method { get; init; } = "GET";

    public required string Uri { get; init; }

    public string? Host { get; init; }

    public string Scheme { get; init; } = "http";

    public IPAddress? SourceIp { get; init; }

    public int? SourcePort { get; init; }

    public IPAddress? DestinationIp { get; init; }

    public int? DestinationPort { get; init; }

    public string? Sni { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Headers { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Queries { get; init; }

    public static string HeaderKey(string name) => Transform.ExpressionText.AsciiLower(name.Replace('-', '_'));
}
