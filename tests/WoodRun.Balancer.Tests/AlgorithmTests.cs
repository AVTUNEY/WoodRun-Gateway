using System.Net;
using WoodRun.Balancer.Algorithms;

namespace WoodRun.Balancer.Tests;

public sealed class AlgorithmTests
{
    [Fact]
    public void Round_robin_serves_each_address_in_proportion_to_its_weight()
    {
        var addresses = Addresses(("10.0.0.1", 10), ("10.0.0.2", 30), ("10.0.0.3", 20));
        var algorithm = new RoundRobinAlgorithm(addresses);

        var counts = Enumerable.Range(0, 600).Select(_ => algorithm.GetPeer(new PeerHandle(), "").Peer!.Value.Address.IpText)
            .GroupBy(static ip => ip).ToDictionary(static group => group.Key, static group => group.Count());

        Assert.Equal(100, counts["10.0.0.1"]);
        Assert.Equal(300, counts["10.0.0.2"]);
        Assert.Equal(200, counts["10.0.0.3"]);
    }

    [Fact]
    public void Round_robin_skips_unavailable_addresses()
    {
        var addresses = Addresses(("10.0.0.1", 10), ("10.0.0.2", 10));
        addresses[0].Available = false;
        var algorithm = new RoundRobinAlgorithm(addresses);

        Assert.All(Enumerable.Range(0, 10), _ => Assert.Equal("10.0.0.2", algorithm.GetPeer(new PeerHandle(), "").Peer!.Value.Address.IpText));
    }

    [Fact]
    public void Least_connections_prefers_fewer_connections_per_weight_and_moves_on_after_a_failure()
    {
        var addresses = Addresses(("10.0.0.1", 100), ("10.0.0.2", 100));
        var algorithm = new LeastConnectionsAlgorithm(addresses);
        var busy = new PeerHandle();
        var first = algorithm.GetPeer(busy, "").Peer!.Value.Address;

        var handle = new PeerHandle();
        var second = algorithm.GetPeer(handle, "").Peer!.Value.Address;
        var retried = algorithm.GetPeer(handle, "").Peer!.Value.Address;

        Assert.NotEqual(first, second);
        Assert.Equal(first, retried);
        Assert.Equal(2, first.Connections);
    }

    [Fact]
    public void Latency_prefers_the_faster_address()
    {
        var addresses = Addresses(("10.0.0.1", 100), ("10.0.0.2", 100));
        var algorithm = new LatencyAlgorithm(addresses, TimeProvider.System);
        var slow = new PeerHandle { Address = addresses[0] };
        var fast = new PeerHandle { Address = addresses[1] };
        algorithm.AfterBalance(slow, TimeSpan.FromMilliseconds(500));
        algorithm.AfterBalance(fast, TimeSpan.FromMilliseconds(5));

        Assert.Equal("10.0.0.2", algorithm.GetPeer(new PeerHandle(), "").Peer!.Value.Address.IpText);
    }

    private static List<BalancerAddress> Addresses(params (string Ip, int Weight)[] entries) =>
        [.. entries.SelectMany(static entry =>
        {
            var target = BalancerTarget.Parse(entry.Ip + ":80", entry.Weight)!;
            target.SetAddresses([IPAddress.Parse(entry.Ip)]);
            return target.Addresses;
        })];
}
