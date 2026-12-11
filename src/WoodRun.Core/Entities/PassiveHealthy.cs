namespace WoodRun.Core.Entities;

public sealed record PassiveHealthy
{
    public IReadOnlyList<int>? HttpStatuses { get; init; }

    public int? Successes { get; init; }
}
