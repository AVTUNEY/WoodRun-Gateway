using System.Net;
using WoodRun.Balancer.Health;
using WoodRun.Core.Entities;

namespace WoodRun.Balancer.Tests;

public sealed class BalancerRefreshTests
{
    [Fact]
    public async Task Refresh_swaps_in_new_addresses_and_keeps_unchanged_ones()
    {
        var resolver = new ScriptedResolver(["10.0.0.1"]);
        var balancer = new UpstreamBalancer(Upstream(), [BalancerTarget.Parse("svc.test:8080", 100)!], TimeProvider.System, new HealthStore());

        await balancer.EnsureResolvedAsync(resolver, TestContext.Current.CancellationToken);
        var unchanged = await balancer.RefreshAsync(resolver, TestContext.Current.CancellationToken);
        resolver.Addresses = ["10.0.0.2", "10.0.0.3"];
        var changed = await balancer.RefreshAsync(resolver, TestContext.Current.CancellationToken);

        Assert.False(unchanged);
        Assert.True(changed);
        Assert.Equal(["10.0.0.2", "10.0.0.3"], balancer.Addresses.Select(static address => address.IpText));
        Assert.Equal("10.0.0", balancer.GetPeer(new PeerHandle(), "").Peer!.Value.Address.IpText[..6]);
    }

    [Fact]
    public async Task A_target_without_addresses_makes_the_balancer_unhealthy()
    {
        var resolver = new ScriptedResolver([]);
        var balancer = new UpstreamBalancer(Upstream(), [BalancerTarget.Parse("gone.test:80", 100)!], TimeProvider.System, new HealthStore());

        await balancer.EnsureResolvedAsync(resolver, TestContext.Current.CancellationToken);

        Assert.False(balancer.IsHealthy());
        Assert.Equal(BalancerErrors.BalancerUnhealthy, balancer.GetPeer(new PeerHandle(), "").Error);
    }

    private static Upstream Upstream() => new()
    {
        Id = "u",
        Name = "svc",
        Healthchecks = new Healthchecks
        {
            Active = new ActiveHealthcheck { HttpsVerifyCertificate = true, Healthy = new ActiveHealthy(), Unhealthy = new ActiveUnhealthy() },
            Passive = new PassiveHealthcheck { Healthy = new PassiveHealthy(), Unhealthy = new PassiveUnhealthy() },
        },
    };

    private sealed class ScriptedResolver(string[] addresses) : ITargetResolver
    {
        public string[] Addresses { get; set; } = addresses;

        public ValueTask<TargetResolution> ResolveTargetAsync(BalancerTarget target, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new TargetResolution(
                [.. Addresses.Select(address => new ResolvedAddress(IPAddress.Parse(address), address, target.Port, target.Weight))],
                DateTimeOffset.UtcNow.AddSeconds(30)));
    }
}
