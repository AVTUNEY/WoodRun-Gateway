using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Strategy;

public sealed record PageRequest
{
    public int Size { get; init; } = 100;

    public string? Offset { get; init; }

    public string? ForeignField { get; init; }

    public JsonObject? ForeignKey { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public bool TagsAny { get; init; }
}
