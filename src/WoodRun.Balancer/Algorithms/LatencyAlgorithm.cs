namespace WoodRun.Balancer.Algorithms;

internal sealed class LatencyAlgorithm(IReadOnlyList<BalancerAddress> addresses, TimeProvider time) : IBalancingAlgorithm
{
    private const double DecaySeconds = 10;

    private readonly Dictionary<BalancerAddress, LatencyScore> _scores = addresses.ToDictionary(static address => address, _ => new LatencyScore(time.GetTimestamp()));

    public PeerResult GetPeer(PeerHandle handle, string hashValue)
    {
        handle.RetryCount++;
        if (handle.Address is { } previous)
        {
            handle.FailedAddresses.Add(previous);
        }

        BalancerAddress? best = null;
        var bestScore = double.MaxValue;
        foreach (var address in addresses)
        {
            if (!address.Available || handle.FailedAddresses.Contains(address))
            {
                continue;
            }

            var score = _scores[address].Current(time, 0, DecaySeconds) / address.Weight;
            if (best is null || score < bestScore)
            {
                (best, bestScore) = (address, score);
            }
        }

        if (best is null)
        {
            return PeerResult.Failed(BalancerErrors.NoPeersAvailable);
        }

        handle.Address = best;
        return PeerResult.Found(new Peer(best.Ip, best.Port, best.HostHeader, best));
    }

    public void AfterBalance(PeerHandle handle, TimeSpan roundTrip)
    {
        if (handle.Address is { } address && _scores.TryGetValue(address, out var score))
        {
            score.Update(time, roundTrip.TotalSeconds, DecaySeconds);
        }
    }
}
