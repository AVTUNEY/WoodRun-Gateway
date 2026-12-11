namespace WoodRun.Core.Entities;

public sealed record PassiveHealthcheck
{
    public HealthcheckType? Type { get; init; }

    public required PassiveHealthy Healthy { get; init; }

    public required PassiveUnhealthy Unhealthy { get; init; }
}
