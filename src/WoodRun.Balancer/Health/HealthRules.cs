using System.Collections.Frozen;
using WoodRun.Core.Entities;

namespace WoodRun.Balancer.Health;

public sealed record HealthRules(
    FrozenSet<int> HealthyStatuses,
    int Successes,
    FrozenSet<int> UnhealthyStatuses,
    int TcpFailures,
    int Timeouts,
    int HttpFailures,
    bool IsTcp)
{
    public static HealthRules Passive(PassiveHealthcheck passive)
    {
        ArgumentNullException.ThrowIfNull(passive);
        return new(
            (passive.Healthy.HttpStatuses ?? []).ToFrozenSet(),
            passive.Healthy.Successes ?? 0,
            (passive.Unhealthy.HttpStatuses ?? []).ToFrozenSet(),
            passive.Unhealthy.TcpFailures ?? 0,
            passive.Unhealthy.Timeouts ?? 0,
            passive.Unhealthy.HttpFailures ?? 0,
            passive.Type == HealthcheckType.Tcp);
    }

    public static HealthRules Active(ActiveHealthcheck active)
    {
        ArgumentNullException.ThrowIfNull(active);
        return new(
            (active.Healthy.HttpStatuses ?? []).ToFrozenSet(),
            active.Healthy.Successes ?? 0,
            (active.Unhealthy.HttpStatuses ?? []).ToFrozenSet(),
            active.Unhealthy.TcpFailures ?? 0,
            active.Unhealthy.Timeouts ?? 0,
            active.Unhealthy.HttpFailures ?? 0,
            active.Type == HealthcheckType.Tcp);
    }
}
