using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

public sealed record Route
{
    public required string Id { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public string? Name { get; init; }

    public required IReadOnlyList<Protocol> Protocols { get; init; }

    public required int HttpsRedirectStatusCode { get; init; }

    public required bool StripPath { get; init; }

    public required bool PreserveHost { get; init; }

    public required bool RequestBuffering { get; init; }

    public required bool ResponseBuffering { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public EntityReference? Service { get; init; }

    public IReadOnlyList<string>? Snis { get; init; }

    public IReadOnlyList<RouteEndpoint>? Sources { get; init; }

    public IReadOnlyList<RouteEndpoint>? Destinations { get; init; }

    public IReadOnlyList<string>? Methods { get; init; }

    public IReadOnlyList<string>? Hosts { get; init; }

    public IReadOnlyList<string>? Paths { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Headers { get; init; }

    public long? RegexPriority { get; init; }

    public PathHandling? PathHandling { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Expression { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? Priority { get; init; }
}
