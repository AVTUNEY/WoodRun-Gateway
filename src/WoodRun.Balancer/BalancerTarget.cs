using System.Globalization;
using System.Net;

namespace WoodRun.Balancer;

public sealed class BalancerTarget
{
    private BalancerTarget(string name, int port, int weight)
    {
        Name = name;
        Port = port;
        Weight = weight;
        IsName = !IPAddress.TryParse(name.Trim('[', ']'), out _);
    }

    public string Name { get; }

    public int Port { get; }

    public int Weight { get; }

    public bool IsName { get; }

    public IReadOnlyList<BalancerAddress> Addresses { get; private set; } = [];

    public static BalancerTarget? Parse(string target, int weight)
    {
        var colon = target.LastIndexOf(':');
        if (colon <= 0 || !int.TryParse(target.AsSpan(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var port))
        {
            return null;
        }

        return new BalancerTarget(target[..colon], port, weight);
    }

    public void SetAddresses(IEnumerable<IPAddress> addresses) =>
        Addresses = [.. addresses.Select(address => new BalancerAddress(this, address, IsName ? address.ToString() : Name, Port, Weight))];

    public BalancerTarget WithAddresses(IEnumerable<ResolvedAddress> addresses)
    {
        var copy = new BalancerTarget(Name, Port, Weight);
        copy.Addresses = [.. addresses.Select(address => new BalancerAddress(copy, address.Ip, address.IpText, address.Port, address.Weight))];
        return copy;
    }
}
