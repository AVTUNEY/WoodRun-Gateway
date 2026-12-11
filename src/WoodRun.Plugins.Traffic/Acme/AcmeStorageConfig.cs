using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeStorageConfig
{
    public AcmeShmStorageConfig? Shm { get; init; } = new();

    public JsonObject? Woodrun { get; init; } = [];

    public AcmeRedisStorageConfig? Redis { get; init; }

    public AcmeConsulStorageConfig? Consul { get; init; }

    public AcmeVaultStorageConfig? Vault { get; init; }
}
