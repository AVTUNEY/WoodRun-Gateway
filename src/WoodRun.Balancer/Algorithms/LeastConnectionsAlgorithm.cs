namespace WoodRun.Balancer.Algorithms;

internal sealed class LeastConnectionsAlgorithm(IReadOnlyList<BalancerAddress> addresses) : IBalancingAlgorithm
{
    public PeerResult GetPeer(PeerHandle handle, string hashValue)
    {
        handle.RetryCount++;
        if (handle.Address is { } previous)
        {
            handle.FailedAddresses.Add(previous);
            Release(handle);
        }

        var address = Best(handle.FailedAddresses) ?? Retry(handle);
        if (address is null)
        {
            return PeerResult.Failed(BalancerErrors.NoPeersAvailable);
        }

        handle.Address = address;
        address.Connected();
        return PeerResult.Found(new Peer(address.Ip, address.Port, address.HostHeader, address));
    }

    public void Release(PeerHandle handle)
    {
        if (handle.Address is { } address)
        {
            address.Released();
            handle.Address = null;
        }
    }

    private BalancerAddress? Retry(PeerHandle handle)
    {
        if (handle.FailedAddresses.Count == 0)
        {
            return null;
        }

        handle.FailedAddresses.Clear();
        return Best(handle.FailedAddresses);
    }

    private BalancerAddress? Best(HashSet<BalancerAddress> excluded)
    {
        BalancerAddress? best = null;
        var bestScore = double.MaxValue;
        foreach (var address in addresses)
        {
            if (!address.Available || excluded.Contains(address))
            {
                continue;
            }

            var score = address.Weight == 0 ? double.PositiveInfinity : (address.Connections + 1.0) / address.Weight;
            if (best is null || score < bestScore)
            {
                (best, bestScore) = (address, score);
            }
        }

        return best;
    }
}
