using WoodRun.Balancer.Health;

namespace WoodRun.Balancer.Tests;

public sealed class TargetHealthTests
{
    [Fact]
    public void Failures_below_the_limit_make_a_target_mostly_healthy()
    {
        var health = new TargetHealth();

        var first = health.Report(HealthStatus.Unhealthy, 3, HealthCounter.Http);
        var second = health.Report(HealthStatus.Unhealthy, 3, HealthCounter.Http);

        Assert.Equal(HealthStatus.MostlyHealthy, first);
        Assert.Null(second);
        Assert.True(health.IsAvailable);
    }

    [Fact]
    public void Reaching_the_limit_makes_a_target_unhealthy()
    {
        var health = new TargetHealth();

        health.Report(HealthStatus.Unhealthy, 2, HealthCounter.Tcp);
        var changed = health.Report(HealthStatus.Unhealthy, 2, HealthCounter.Tcp);

        Assert.Equal(HealthStatus.Unhealthy, changed);
        Assert.False(health.IsAvailable);
    }

    [Fact]
    public void A_success_clears_failure_counters()
    {
        var health = new TargetHealth();

        health.Report(HealthStatus.Unhealthy, 2, HealthCounter.Http);
        health.Report(HealthStatus.Healthy, 5, HealthCounter.Success);
        var afterReset = health.Report(HealthStatus.Unhealthy, 2, HealthCounter.Http);

        Assert.Null(afterReset);
        Assert.Equal(HealthStatus.MostlyHealthy, health.Status);
    }

    [Fact]
    public void Failure_kinds_count_separately()
    {
        var health = new TargetHealth();

        health.Report(HealthStatus.Unhealthy, 2, HealthCounter.Http);
        health.Report(HealthStatus.Unhealthy, 2, HealthCounter.Tcp);
        var timeout = health.Report(HealthStatus.Unhealthy, 2, HealthCounter.Timeout);

        Assert.Null(timeout);
        Assert.True(health.IsAvailable);
    }

    [Fact]
    public void Successes_bring_an_unhealthy_target_back()
    {
        var health = new TargetHealth();
        health.Force(HealthStatus.Unhealthy);

        var first = health.Report(HealthStatus.Healthy, 2, HealthCounter.Success);
        var second = health.Report(HealthStatus.Healthy, 2, HealthCounter.Success);

        Assert.Equal(HealthStatus.MostlyUnhealthy, first);
        Assert.Equal(HealthStatus.Healthy, second);
        Assert.True(health.IsAvailable);
    }

    [Fact]
    public void A_zero_limit_disables_counting()
    {
        var health = new TargetHealth();

        Assert.Null(health.Report(HealthStatus.Unhealthy, 0, HealthCounter.Http));
        Assert.Equal(HealthStatus.Healthy, health.Status);
    }

    [Fact]
    public void Reports_matching_the_current_state_are_ignored()
    {
        var health = new TargetHealth();

        Assert.Null(health.Report(HealthStatus.Healthy, 1, HealthCounter.Success));
        Assert.Equal(HealthStatus.Healthy, health.Status);
    }
}
