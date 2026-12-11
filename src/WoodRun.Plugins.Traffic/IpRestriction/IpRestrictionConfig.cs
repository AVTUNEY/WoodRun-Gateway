namespace WoodRun.Plugins.Traffic.IpRestriction;

internal sealed record IpRestrictionConfig
{
    public IReadOnlyList<string>? Allow { get; init; }

    public IReadOnlyList<string>? Deny { get; init; }

    public double? Status { get; init; }

    public string? Message { get; init; }
}
