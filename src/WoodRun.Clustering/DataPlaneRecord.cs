using System.Text.Json.Nodes;

namespace WoodRun.Clustering;

public sealed record DataPlaneRecord
{
    public required string Id { get; init; }

    public required string Hostname { get; init; }

    public required string Ip { get; init; }

    public required string Version { get; init; }

    public JsonObject? Labels { get; init; }

    public string ConfigHash { get; init; } = Hashing.ConfigHash.Empty;

    public long LastSeen { get; init; }

    public string SyncStatus { get; init; } = "unknown";

    public long? CertificateExpiry { get; init; }
}
