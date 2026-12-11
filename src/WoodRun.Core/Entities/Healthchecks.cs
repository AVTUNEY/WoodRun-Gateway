namespace WoodRun.Core.Entities;

public sealed record Healthchecks
{
    public required ActiveHealthcheck Active { get; init; }

    public required PassiveHealthcheck Passive { get; init; }

    public double? Threshold { get; init; }
}
