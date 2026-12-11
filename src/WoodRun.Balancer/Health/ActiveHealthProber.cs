namespace WoodRun.Balancer.Health;

internal sealed class ActiveHealthProber(UpstreamBalancer balancer, TimeProvider time)
{
    public Task RunAsync(CancellationToken cancellationToken)
    {
        var active = balancer.Upstream.Healthchecks.Active;
        return Task.WhenAll(
            LoopAsync(active.Healthy.Interval ?? 0, healthyGroup: true, cancellationToken),
            LoopAsync(active.Unhealthy.Interval ?? 0, healthyGroup: false, cancellationToken));
    }

    private async Task LoopAsync(double intervalSeconds, bool healthyGroup, CancellationToken cancellationToken)
    {
        if (intervalSeconds <= 0)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds), time);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await ProbeGroupAsync(healthyGroup, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private Task ProbeGroupAsync(bool healthyGroup, CancellationToken cancellationToken)
    {
        var check = balancer.Upstream.Healthchecks.Active;
        var probes = balancer.Addresses
            .Where(address => address.Weight > 0 && address.Available == healthyGroup)
            .Select(address => ActiveProbe.RunAsync(address, check, balancer.Upstream.HostHeader, balancer.ActiveRules, cancellationToken));
        return Task.WhenAll(probes);
    }
}
