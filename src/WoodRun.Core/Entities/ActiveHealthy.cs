namespace WoodRun.Core.Entities;

public sealed record ActiveHealthy
{
    public double? Interval { get; init; }

    public IReadOnlyList<int>? HttpStatuses { get; init; }

    public int? Successes { get; init; }
}
