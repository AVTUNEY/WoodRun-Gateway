namespace WoodRun.Schema.Definitions;

public sealed record Deprecation
{
    public string? Message { get; init; }

    public string? RemovalInVersion { get; init; }

    public IReadOnlyList<ReplacedWith>? ReplacedWith { get; init; }

    public Literal? OldDefault { get; init; }
}
