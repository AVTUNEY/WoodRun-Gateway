namespace WoodRun.Balancer.Algorithms;

internal sealed class RoundRobinAlgorithm : IBalancingAlgorithm
{
    private readonly BalancerAddress[] _wheel;
    private int _pointer;

    public RoundRobinAlgorithm(IReadOnlyList<BalancerAddress> addresses)
    {
        var divisor = 0;
        foreach (var address in addresses)
        {
            divisor = Gcd(divisor, address.Weight);
        }

        var wheel = new List<BalancerAddress>();
        foreach (var address in addresses)
        {
            var points = divisor == 0 ? 0 : address.Weight / divisor;
            for (var point = 0; point < points; point++)
            {
                wheel.Add(address);
            }
        }

        _wheel = [.. wheel];
        Random.Shared.Shuffle(_wheel);
    }

    public PeerResult GetPeer(PeerHandle handle, string hashValue)
    {
        handle.RetryCount++;
        var size = _wheel.Length;
        for (var step = 0; step < size; step++)
        {
            var position = (int)((uint)Interlocked.Increment(ref _pointer) % (uint)size);
            var address = _wheel[position];
            if (address.Available)
            {
                handle.Address = address;
                return PeerResult.Found(new Peer(address.Ip, address.Port, address.HostHeader, address));
            }
        }

        return PeerResult.Failed(BalancerErrors.NoPeersAvailable);
    }

    private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
}
