namespace WoodRun.Core.Entities;

public sealed record KeySet
{
    public required string Id { get; init; }

    public string? Name { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }
}
