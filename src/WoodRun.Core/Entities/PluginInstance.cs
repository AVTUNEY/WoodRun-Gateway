using System.Text.Json.Nodes;

namespace WoodRun.Core.Entities;

public sealed record PluginInstance
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string? InstanceName { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public EntityReference? Route { get; init; }

    public EntityReference? Service { get; init; }

    public EntityReference? Consumer { get; init; }

    public required JsonObject Config { get; init; }

    public required IReadOnlyList<Protocol> Protocols { get; init; }

    public required bool Enabled { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
}
