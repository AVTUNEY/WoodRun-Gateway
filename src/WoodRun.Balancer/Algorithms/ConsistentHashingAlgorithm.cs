using System.Globalization;

namespace WoodRun.Balancer.Algorithms;

internal sealed class ConsistentHashingAlgorithm : IBalancingAlgorithm
{
    public const int DefaultPoints = 1000;

    private const int ServerPoints = 160;

    private readonly BalancerAddress?[] _continuum;
    private readonly int _points;

    public ConsistentHashingAlgorithm(IReadOnlyList<BalancerTarget> targets, int? slots)
    {
        _points = slots is { } size && size >= DefaultPoints ? size : DefaultPoints;
        _continuum = new BalancerAddress?[_points + 1];
        var sorted = targets.OrderBy(static target => target.Name, StringComparer.Ordinal).ThenBy(static target => target.Port).ToList();
        var totalWeight = sorted.Sum(static target => target.Addresses.Sum(static address => address.Weight));
        foreach (var address in sorted.SelectMany(static target => target.Addresses.OrderBy(static address => address.IpText + ":" + address.Port.ToString(CultureInfo.InvariantCulture), StringComparer.Ordinal)))
        {
            if (!Place(address, totalWeight, sorted.Count))
            {
                Array.Clear(_continuum);
                return;
            }
        }
    }

    public PeerResult GetPeer(PeerHandle handle, string hashValue)
    {
        handle.RetryCount++;
        handle.HashIndex ??= IndexOf(hashValue);
        var index = handle.HashIndex.Value;
        for (var step = 0; step < _points; step++)
        {
            if (index == 0)
            {
                index = _points;
            }

            if (_continuum[index] is { Available: true } address)
            {
                handle.Address = address;
                return PeerResult.Found(new Peer(address.Ip, address.Port, address.HostHeader, address));
            }

            index--;
        }

        return PeerResult.Failed(BalancerErrors.NoPeersAvailable);
    }

    private int IndexOf(string value) => (int)(XxHash32.Hash(value) % (uint)_points) + 1;

    private bool Place(BalancerAddress address, int totalWeight, int targetCount)
    {
        var entries = totalWeight == 0 ? 0 : (int)Math.Floor((double)address.Weight / totalWeight * targetCount * ServerPoints);
        if (address.Weight > 0 && entries == 0)
        {
            entries = 1;
        }

        var prefix = address.IpText + "::" + address.Port.ToString(CultureInfo.InvariantCulture) + " ";
        for (var entry = 1; entry <= entries; entry++)
        {
            var index = IndexOf(prefix + entry.ToString(CultureInfo.InvariantCulture));
            if (_continuum[index] is null)
            {
                _continuum[index] = address;
            }
            else
            {
                entries++;
            }

            if (entry + 1 > _points)
            {
                return false;
            }
        }

        return true;
    }
}
