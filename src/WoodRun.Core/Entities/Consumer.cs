namespace WoodRun.Core.Entities;

public sealed record Consumer
{
    public required string Id { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public string? Username { get; init; }

    public string? CustomId { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
}
