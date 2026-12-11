namespace WoodRun.Balancer.Health;

public static class PassiveReports
{
    public static HealthStatus? HttpStatus(TargetHealth health, HealthRules rules, int status)
    {
        ArgumentNullException.ThrowIfNull(health);
        ArgumentNullException.ThrowIfNull(rules);
        if (rules.HealthyStatuses.Contains(status))
        {
            return health.Report(HealthStatus.Healthy, rules.Successes, HealthCounter.Success);
        }

        return rules.UnhealthyStatuses.Contains(status) || status == 0
            ? health.Report(HealthStatus.Unhealthy, rules.HttpFailures, HealthCounter.Http)
            : null;
    }

    public static HealthStatus? TcpFailure(TargetHealth health, HealthRules rules) =>
        health.Report(HealthStatus.Unhealthy, rules.TcpFailures, HealthCounter.Tcp);

    public static HealthStatus? Timeout(TargetHealth health, HealthRules rules) =>
        health.Report(HealthStatus.Unhealthy, rules.Timeouts, HealthCounter.Timeout);

    public static HealthStatus? Success(TargetHealth health, HealthRules rules) =>
        health.Report(HealthStatus.Healthy, rules.Successes, HealthCounter.Success);
}
