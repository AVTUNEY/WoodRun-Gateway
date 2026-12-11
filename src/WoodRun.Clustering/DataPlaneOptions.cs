using System.Text.Json.Nodes;

namespace WoodRun.Clustering;

public sealed record DataPlaneOptions
{
    public required string ControlPlane { get; init; }

    public required string NodeId { get; init; }

    public required string Hostname { get; init; }

    public required string Version { get; init; }

    public required IReadOnlyDictionary<string, string> Plugins { get; init; }

    public JsonObject? Labels { get; init; }

    public required ClusterTls Tls { get; init; }

    public int MaxPayload { get; init; } = 16777216;
}
