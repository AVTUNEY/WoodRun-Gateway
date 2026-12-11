namespace WoodRun.Core.Entities;

public sealed record Parameter
{
    public long? CreatedAt { get; init; }

    public required string Key { get; init; }

    public required string Value { get; init; }
}
