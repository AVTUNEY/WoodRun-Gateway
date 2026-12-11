using System.Net;
using WoodRun.Balancer.Health;

namespace WoodRun.Balancer;

public sealed class BalancerAddress(BalancerTarget target, IPAddress ip, string ipText, int port, int weight)
{
    private int _connections;

    public BalancerTarget Target { get; } = target;

    public IPAddress Ip { get; } = ip;

    public string IpText { get; } = ipText;

    public int Port { get; } = port;

    public int Weight { get; } = weight;

    public string? HostHeader => Target.IsName ? Target.Name : null;

    public TargetHealth Health { get; private set; } = new();

    public bool Available
    {
        get => Health.IsAvailable;
        set => Health.Force(value ? HealthStatus.Healthy : HealthStatus.Unhealthy);
    }

    public void AttachHealth(TargetHealth health) => Health = health;

    public int Connections => Volatile.Read(ref _connections);

    public void Connected() => Interlocked.Increment(ref _connections);

    public void Released() => Interlocked.Decrement(ref _connections);
}
