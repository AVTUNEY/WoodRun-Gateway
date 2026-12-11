using System.Text.Json.Nodes;

namespace WoodRun.Core.Entities;

public sealed record Vault
{
    public required string Id { get; init; }

    public required string Prefix { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public required JsonObject Config { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
}
