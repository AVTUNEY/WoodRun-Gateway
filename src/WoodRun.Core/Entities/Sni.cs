namespace WoodRun.Core.Entities;

public sealed record Sni
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public required EntityReference Certificate { get; init; }
}
