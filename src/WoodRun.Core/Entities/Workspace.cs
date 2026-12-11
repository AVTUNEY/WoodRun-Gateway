using System.Text.Json.Nodes;

namespace WoodRun.Core.Entities;

public sealed record Workspace
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string? Comment { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public required JsonObject Meta { get; init; }

    public required JsonObject Config { get; init; }
}
